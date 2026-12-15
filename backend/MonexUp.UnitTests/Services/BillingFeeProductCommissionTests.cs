using DB.Infra.Context;
using DB.Infra.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Network;
using MonexUp.DTO.Product;

namespace MonexUp.UnitTests.Services
{
    /// <summary>
    /// Comissão por produto (spec 022, research R4) em BillingFeeService.RecordFeesForPayment:
    /// base = pago - entrega; total por porcentagem ou valor fixo; divisão rede/vendedor proporcional a rede%/(rede%+perfil%),
    /// com a sobra de arredondamento para o vendedor. Mesmo ambiente de BillingFeeServiceTests (EF InMemory).
    /// </summary>
    public class BillingFeeProductCommissionTests
    {
        private const long NETWORK_ID = 1;
        private const long SELLER_ID = 55;
        private const long PAYMENT_ID = 9100;

        private static MonexUpContext NewContext() => new(new DbContextOptionsBuilder<MonexUpContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static BillingFeeService Sut(MonexUpContext ctx, double networkCommission, NetworkPlanEnum plan = NetworkPlanEnum.Standard)
        {
            var network = new Mock<INetworkModel>();
            network.SetupGet(m => m.Plan).Returns(plan);
            network.SetupGet(m => m.Commission).Returns(networkCommission);
            network.SetupGet(m => m.WithdrawalPeriod).Returns(30);
            var factory = new Mock<INetworkDomainFactory>();
            factory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);
            network.Setup(m => m.GetById(NETWORK_ID, factory.Object)).Returns(network.Object);
            return new BillingFeeService(ctx, factory.Object, NullLogger<BillingFeeService>.Instance);
        }

        private static void Seed(MonexUpContext ctx, decimal paid, double sellerCommission, decimal delivery = 0m,
            ProductCommissionTypeEnum? commissionType = null, decimal? commissionValue = null, bool withSeller = true)
        {
            ctx.Orders.Add(new Order
            {
                OrderId = 1, NetworkId = NETWORK_ID, SellerId = withSeller ? SELLER_ID : null,
                CustomerName = "Cliente", CustomerEmail = "c@x.com", CustomerDocument = "52998224725",
                Description = "Teste", Amount = paid, PublicCode = "code1", Status = 2,
                DeliveryAmount = delivery, CommissionType = commissionType.HasValue ? (int)commissionType.Value : null,
                CommissionValue = commissionValue,
                StartDate = DateTime.UtcNow.Date, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
            ctx.OrderPayments.Add(new OrderPayment
            {
                PaymentId = PAYMENT_ID, OrderId = 1, GatewayPaymentId = "gw1", Method = 1,
                Amount = paid, PaidAmount = paid, DueDate = DateTime.UtcNow.Date, Status = 2,
                PaidAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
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

        private static double? NetworkFee(MonexUpContext ctx) =>
            ctx.InvoiceFees.Where(f => f.NetworkId == NETWORK_ID && f.UserId == null).Select(f => (double?)f.Amount).SingleOrDefault();

        private static double? SellerFee(MonexUpContext ctx) =>
            ctx.InvoiceFees.Where(f => f.UserId == SELLER_ID).Select(f => (double?)f.Amount).SingleOrDefault();

        [Fact]
        public void Percent_IsAppliedOverPaidMinusDelivery_AndSplitByNetworkAndProfile()
        {
            // Pago 120 com entrega 20 e 10%: total 10 (e não 12). Rede 20 e perfil 10 dividem em 2/3 e 1/3.
            using var ctx = NewContext();
            Seed(ctx, paid: 120m, sellerCommission: 10, delivery: 20m, ProductCommissionTypeEnum.Percent, 10m);

            var inserted = Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(2, inserted);
            Assert.Equal(6.67, NetworkFee(ctx));
            Assert.Equal(3.33, SellerFee(ctx));
            Assert.Equal(10.0, Math.Round(NetworkFee(ctx)!.Value + SellerFee(ctx)!.Value, 2));
        }

        [Fact]
        public void Percent_WithoutDelivery_UsesWholePaidAmount()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10, commissionType: ProductCommissionTypeEnum.Percent, commissionValue: 10m);

            Sut(ctx, networkCommission: 10).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(5.0, NetworkFee(ctx));
            Assert.Equal(5.0, SellerFee(ctx));
        }

        [Fact]
        public void Fixed_IsTheTotalRegardlessOfPaidAmount_AndSplitProportionally()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 120m, sellerCommission: 10, delivery: 20m, ProductCommissionTypeEnum.Fixed, 7m);

            Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(4.67, NetworkFee(ctx));
            Assert.Equal(2.33, SellerFee(ctx));
        }

        [Fact]
        public void Split_RoundingRemainderGoesToSeller()
        {
            // 10,01 com rede 2 e perfil 1: rede = round(6,673) = 6,67; vendedor = 10,01 - 6,67 = 3,34.
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 1, commissionType: ProductCommissionTypeEnum.Fixed, commissionValue: 10.01m);

            Sut(ctx, networkCommission: 2).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(6.67, NetworkFee(ctx));
            Assert.Equal(3.34, SellerFee(ctx));
        }

        [Fact]
        public void Split_EqualShares_NetworkRoundsAwayFromZeroAndSellerKeepsTheRest()
        {
            // 0,05 dividido 1:1 -> rede 0,03 (2,5 arredonda para cima), vendedor 0,02.
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 1, commissionType: ProductCommissionTypeEnum.Fixed, commissionValue: 0.05m);

            Sut(ctx, networkCommission: 1).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(0.03, NetworkFee(ctx));
            Assert.Equal(0.02, SellerFee(ctx));
        }

        [Fact]
        public void BothPercentagesZero_EverythingGoesToSeller()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0, commissionType: ProductCommissionTypeEnum.Percent, commissionValue: 10m);

            var inserted = Sut(ctx, networkCommission: 0).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            Assert.Null(NetworkFee(ctx));
            Assert.Equal(10.0, SellerFee(ctx));
        }

        [Fact]
        public void ProfileZero_NetworkPositive_EverythingGoesToNetwork()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0, commissionType: ProductCommissionTypeEnum.Percent, commissionValue: 10m);

            Sut(ctx, networkCommission: 30).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(10.0, NetworkFee(ctx));
            Assert.Null(SellerFee(ctx));
        }

        [Fact]
        public void NoSeller_EverythingGoesToNetwork_EvenWithZeroNetworkPercentage()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 0, commissionType: ProductCommissionTypeEnum.Percent, commissionValue: 10m, withSeller: false);

            var inserted = Sut(ctx, networkCommission: 0).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(1, inserted);
            Assert.Equal(10.0, NetworkFee(ctx));
            Assert.Empty(ctx.InvoiceFees.Where(f => f.UserId != null).ToList());
        }

        [Fact]
        public void ProductWithZeroPercent_CreatesNoCommissionRows()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10, commissionType: ProductCommissionTypeEnum.Percent, commissionValue: 0m);

            Assert.Equal(0, Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID));
            Assert.Empty(ctx.InvoiceFees.ToList());
        }

        [Fact]
        public void DeliveryGreaterThanPaid_BaseIsFlooredAtZero()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 10m, sellerCommission: 10, delivery: 30m, ProductCommissionTypeEnum.Percent, 50m);

            Assert.Equal(0, Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID));
            Assert.Empty(ctx.InvoiceFees.ToList());
        }

        [Fact]
        public void PlatformFee_OnFreePlan_IsOverFullPaidAmountIncludingDelivery()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 120m, sellerCommission: 10, delivery: 20m, ProductCommissionTypeEnum.Percent, 10m);

            Sut(ctx, networkCommission: 20, NetworkPlanEnum.Free).RecordFeesForPayment(PAYMENT_ID);

            var platform = Assert.Single(ctx.InvoiceFees.Where(f => f.NetworkId == null && f.UserId == null).ToList());
            Assert.Equal(6.0, platform.Amount);
        }

        [Fact]
        public void Legacy_OrderWithoutProductCommission_KeepsNetworkAndProfilePercentagesOverPaid()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10);

            Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(20.0, NetworkFee(ctx));
            Assert.Equal(10.0, SellerFee(ctx));
        }

        [Fact]
        public void Legacy_OrderWithDeliveryButNoProductCommission_ExcludesDeliveryFromBase()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 100m, sellerCommission: 10, delivery: 20m);

            Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID);

            Assert.Equal(16.0, NetworkFee(ctx));
            Assert.Equal(8.0, SellerFee(ctx));
        }

        [Fact]
        public void Rows_RecordFullPaidAmountInCents()
        {
            using var ctx = NewContext();
            Seed(ctx, paid: 120m, sellerCommission: 10, delivery: 20m, ProductCommissionTypeEnum.Percent, 10m);

            Sut(ctx, networkCommission: 20).RecordFeesForPayment(PAYMENT_ID);

            Assert.All(ctx.InvoiceFees.ToList(), f => Assert.Equal(12000, f.PaidAmountCentsAtRecord));
        }
    }
}
