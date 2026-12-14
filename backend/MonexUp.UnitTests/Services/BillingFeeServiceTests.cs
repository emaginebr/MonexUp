using DB.Infra.Context;
using DB.Infra.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Network;

namespace MonexUp.UnitTests.Services
{
    /// <summary>
    /// Geração de comissões (BillingFeeService.RecordFeesForPayment) a partir de uma parcela paga.
    /// A rede vem do INetworkDomainFactory mockado; cobrança, parcela, vínculo e comissões usam um MonexUpContext em memória.
    ///
    /// Limites conhecidos de teste unitário (verificados só contra Postgres real):
    ///  - A idempotência depende do índice único (payment_id, user_id, role); o provider InMemory não o aplica.
    ///  - ReversePayment usa SQL bruto (ExecuteSqlInterpolated), que o InMemory não suporta.
    /// </summary>
    public class BillingFeeServiceTests
    {
        private const long NETWORK_ID = 1;
        private const long SELLER_ID = 55;
        private const long PAYMENT_ID = 9100;

        private static MonexUpContext NewContext()
        {
            var options = new DbContextOptionsBuilder<MonexUpContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new MonexUpContext(options);
        }

        private static Mock<INetworkDomainFactory> NetworkFactoryReturning(
            long networkId, NetworkPlanEnum plan, double commission, int withdrawalPeriod)
        {
            var network = new Mock<INetworkModel>();
            network.SetupGet(m => m.Plan).Returns(plan);
            network.SetupGet(m => m.Commission).Returns(commission);
            network.SetupGet(m => m.WithdrawalPeriod).Returns(withdrawalPeriod);

            var factory = new Mock<INetworkDomainFactory>();
            factory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);
            network.Setup(m => m.GetById(networkId, factory.Object)).Returns(network.Object);
            return factory;
        }

        private static BillingFeeService Sut(MonexUpContext ctx, NetworkPlanEnum plan, double commission, int withdrawalPeriod = 30)
        {
            var factory = NetworkFactoryReturning(NETWORK_ID, plan, commission, withdrawalPeriod);
            return new BillingFeeService(ctx, factory.Object, NullLogger<BillingFeeService>.Instance);
        }

        /// <summary>Cobrança com vendedor (perfil com a comissão dada) e uma parcela paga.</summary>
        private static void Seed(MonexUpContext ctx, decimal paid, double sellerCommission, bool withSeller = true, DateTime? paidAt = null)
        {
            ctx.Orders.Add(new Order
            {
                OrderId = 1, NetworkId = NETWORK_ID, SellerId = withSeller ? SELLER_ID : null,
                CustomerName = "Cliente", CustomerEmail = "c@x.com", CustomerDocument = "52998224725",
                Description = "Teste", Amount = paid, PublicCode = "code1", Status = 2,
                StartDate = DateTime.UtcNow.Date, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
            ctx.OrderPayments.Add(new OrderPayment
            {
                PaymentId = PAYMENT_ID, OrderId = 1, GatewayPaymentId = "gw1", Method = 1,
                Amount = paid, PaidAmount = paid, DueDate = DateTime.UtcNow.Date, Status = 2,
                PaidAt = paidAt ?? DateTime.UtcNow, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
            if (withSeller)
            {
                var profile = new UserProfile { ProfileId = 10, NetworkId = NETWORK_ID, Name = "Vendedor", Commission = sellerCommission, Level = 2 };
                ctx.UserProfiles.Add(profile);
                ctx.UserNetworks.Add(new UserNetwork
                {
                    UserId = SELLER_ID, NetworkId = NETWORK_ID, ProfileId = profile.ProfileId, Profile = profile, Role = 2
                });
            }
            ctx.SaveChanges();
        }

        [Fact]
        public void RecordFeesForPayment_SellerCommission_IsProfilePercentOfPaidAmount()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 0);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            var sellerFee = Assert.Single(ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).ToList());
            Assert.Equal(10.0, sellerFee.Amount);
            Assert.Equal(PAYMENT_ID, sellerFee.PaymentId);
            Assert.Equal(10000, sellerFee.PaidAmountCentsAtRecord);
            Assert.NotNull(sellerFee.PaidAt);
            Assert.NotNull(sellerFee.WithdrawalDueDate);
        }

        [Fact]
        public void RecordFeesForPayment_WithdrawalDueDate_IsPaidDatePlusNetworkPeriod()
        {
            var paidAt = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10, paidAt: paidAt);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 0, withdrawalPeriod: 15);

            sut.RecordFeesForPayment(PAYMENT_ID);

            var sellerFee = ctx.InvoiceFees.Single(f => f.UserId == SELLER_ID);
            Assert.Equal(paidAt.Date.AddDays(15), sellerFee.WithdrawalDueDate);
        }

        [Fact]
        public void RecordFeesForPayment_FreePlan_WritesPlatformFeeAndNetworkCut()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0, withSeller: false);
            var sut = Sut(ctx, NetworkPlanEnum.Free, commission: 20);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(2, inserted);
            var platformFee = Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == null && f.UserId == null).ToList());
            Assert.Equal(5.0, platformFee.Amount);
            var networkCut = Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
            Assert.Equal(20.0, networkCut.Amount);
        }

        [Fact]
        public void RecordFeesForPayment_StandardPlan_NoPlatformFee()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0, withSeller: false);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Empty(ctx.InvoiceFees.Where(f => f.NetworkId == null && f.UserId == null).ToList());
            Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
        }

        [Fact]
        public void RecordFeesForPayment_UnknownPayment_WritesNothing()
        {
            using var ctx = NewContext();
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            Assert.Equal(0, sut.RecordFeesForPayment(12345));
            Assert.Empty(ctx.InvoiceFees.ToList());
        }

        [Fact]
        public void RecordFeesForPayment_UnknownNetwork_WritesNothing()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            var network = new Mock<INetworkModel>();
            var factory = new Mock<INetworkDomainFactory>();
            factory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);
            network.Setup(m => m.GetById(NETWORK_ID, factory.Object)).Returns((INetworkModel)null!);
            var sut = new BillingFeeService(ctx, factory.Object, NullLogger<BillingFeeService>.Instance);

            Assert.Equal(0, sut.RecordFeesForPayment(PAYMENT_ID));
            Assert.Empty(ctx.InvoiceFees.ToList());
        }

        [Fact]
        public void RecordFeesForPayment_PaidSale_CreatesBothStoreCutAndSellerRows()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(2, inserted);
            var storeCut = Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
            Assert.Equal(20.0, storeCut.Amount);
            Assert.Equal(PAYMENT_ID, storeCut.PaymentId);
            var sellerFee = Assert.Single(ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).ToList());
            Assert.Equal(10.0, sellerFee.Amount);
            Assert.Empty(ctx.InvoiceFees.Where(f => f.NetworkId == null && f.UserId == null).ToList());
        }

        [Fact]
        public void RecordFeesForPayment_SellerZeroCommission_WritesStoreCutButNoSellerRow()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
            Assert.Empty(ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).ToList());
        }

        [Fact]
        public void RecordFeesForPayment_NetworkZeroCommission_WritesSellerRowButNoStoreCut()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 0);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            Assert.Empty(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
            Assert.Equal(10.0, Assert.Single(ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).ToList()).Amount);
        }

        [Fact]
        public void RecordFeesForPayment_PaidAmountDiffersFromAmount_UsesPaidAmount()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            // A base é o valor efetivamente pago e conferido, não o esperado.
            var payment = ctx.OrderPayments.Single();
            payment.PaidAmount = 200m;
            ctx.SaveChanges();
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(40.0, ctx.InvoiceFees.Single(f => f.NetworkId == NETWORK_ID && f.UserId == null).Amount);
            Assert.Equal(20.0, ctx.InvoiceFees.Single(f => f.UserId == SELLER_ID).Amount);
        }

        [Fact]
        public void RecordFeesForPayment_ZeroPaidAmount_CreatesNoRows()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);
            var payment = ctx.OrderPayments.Single();
            payment.PaidAmount = 0m;
            ctx.SaveChanges();
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 20);

            Assert.Equal(0, sut.RecordFeesForPayment(PAYMENT_ID));
            Assert.Empty(ctx.InvoiceFees.ToList());
        }

        [Fact]
        public void RecordFeesForPayment_FeeRoundsToZero_SkipsThatRow()
        {
            using var ctx = NewContext();
            // 0,01 pago: a comissão da rede (1%) dá 0,0001 -> 0,00 e é pulada; a do vendedor (60%) dá 0,01.
            Seed(ctx, paid: 0.01m, sellerCommission: 60);
            var sut = Sut(ctx, NetworkPlanEnum.Standard, commission: 1);

            var inserted = sut.RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            Assert.Empty(ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).ToList());
            Assert.Equal(0.01, Assert.Single(ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).ToList()).Amount);
            Assert.DoesNotContain(ctx.InvoiceFees.ToList(), f => f.Amount == 0);
        }

        [Fact(Skip = "A idempotência vem do índice único do Postgres (payment_id, user_id, role), que o EF InMemory não aplica. " +
                     "Verificar contra um Postgres real.")]
        public void RecordFeesForPayment_ProcessedTwice_DoesNotDuplicateRows()
        {
        }

        [Fact(Skip = "ReversePayment usa SQL bruto (UPDATE no estorno total; INSERT ... SELECT proporcional no parcial), " +
                     "que o EF InMemory não suporta. Verificar contra um Postgres real.")]
        public void ReversePayment_FullAndPartialRefund_BehaveAsSpecified()
        {
        }
    }
}
