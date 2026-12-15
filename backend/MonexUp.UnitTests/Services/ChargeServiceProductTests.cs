using Microsoft.Extensions.Options;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Product;
using MonexUp.DTO.Settings;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Services
{
    /// <summary>Criação de cobrança a partir de um produto da rede (spec 022, FR-008 a FR-013).</summary>
    public class ChargeServiceProductTests
    {
        private const long Seller = 7;
        private const long NetworkId = 1;

        private readonly Mock<IAsaasAppService> _gateway = new();
        private readonly Mock<IPaymentNotificationService> _notification = new();
        private readonly Mock<IOrderModel> _order;
        private Mock<IProductModel> _product = PaymentTestKit.NewProduct();
        private readonly ChargeService _sut;

        public ChargeServiceProductTests()
        {
            _gateway.SetupGet(g => g.IsEnabled).Returns(true);
            _order = PaymentTestKit.NewOrder();
            _order.Setup(o => o.Insert(It.IsAny<IOrderDomainFactory>())).Returns(_order.Object);
            _sut = Build(_product);
        }

        private static ChargeInsertInfo Info(decimal amount = 0m, long productId = 3, DateTime? start = null) => new()
        {
            NetworkId = NetworkId, ProductId = productId, CustomerName = "Ana Souza", CustomerEmail = "Ana@Example.com",
            CustomerDocument = "529.982.247-25", Amount = amount, StartDate = start
        };

        private async Task<PaymentFlowException> Rejected(ChargeInsertInfo info, string code)
        {
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CreateAsync(info, Seller));
            Assert.Equal(code, ex.Code);
            _order.Verify(o => o.Insert(It.IsAny<IOrderDomainFactory>()), Times.Never);
            _notification.Verify(n => n.SendPayLinkAsync(It.IsAny<IOrderModel>(), It.IsAny<CancellationToken>()), Times.Never);
            return ex;
        }

        [Fact]
        public async Task CreateAsync_FixedPrice_ChargesPricePlusDelivery_IgnoringInformedAmount()
        {
            _product.Object.Price = 100m;
            _product.Object.DeliveryPrice = 15m;

            var result = await _sut.CreateAsync(Info(amount: 999m), Seller);

            Assert.Equal(115m, _order.Object.Amount);
            Assert.Equal(15m, _order.Object.DeliveryAmount);
            Assert.Equal(ChargeFrequencyEnum.OneTime, _order.Object.Frequency);
            Assert.Equal("https://monexup.test", new Uri(result.PayUrl).GetLeftPart(UriPartial.Authority));
            _notification.Verify(n => n.SendPayLinkAsync(It.IsAny<IOrderModel>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_FreePrice_UsesInformedAmountPlusDelivery()
        {
            _product = PaymentTestKit.NewProduct(price: null, delivery: 10m);
            var sut = Build(_product);

            await sut.CreateAsync(Info(amount: 30m), Seller);

            Assert.Equal(40m, _order.Object.Amount);
            Assert.Equal(10m, _order.Object.DeliveryAmount);
        }

        [Fact]
        public async Task CreateAsync_NormalizesCustomerData()
        {
            await _sut.CreateAsync(Info(), Seller);

            Assert.Equal("ana@example.com", _order.Object.CustomerEmail);
            Assert.Equal("52998224725", _order.Object.CustomerDocument);
            Assert.Equal(Seller, _order.Object.SellerId);
        }

        [Fact]
        public async Task CreateAsync_UnknownProduct_IsRejected()
        {
            await Rejected(Info(productId: 404), "invalid_request");
        }

        [Fact]
        public async Task CreateAsync_InactiveProduct_IsRejected()
        {
            _product.Object.Status = ProductStatusEnum.Inactive;
            await Rejected(Info(), "invalid_request");
        }

        [Fact]
        public async Task CreateAsync_ProductFromOtherNetwork_IsRejected()
        {
            _product.Object.NetworkId = 2;
            await Rejected(Info(), "invalid_request");
        }

        [Fact]
        public async Task CreateAsync_SellerWithoutMembership_IsForbidden()
        {
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CreateAsync(Info(), 99));
            Assert.Equal("forbidden", ex.Code);
        }

        [Fact]
        public async Task CreateAsync_CopiesProductSnapshotToOrder()
        {
            _product.Object.Code = "ASSIN-01";
            _product.Object.Name = "Clube";
            _product.Object.Price = 100m;
            _product.Object.DeliveryPrice = 20m;
            _product.Object.CommissionType = ProductCommissionTypeEnum.Percent;
            _product.Object.CommissionValue = 10m;
            _product.Object.IsDonation = true;
            _product.Object.ProductType = ProductTypeEnum.Subscription;
            _product.Object.Frequency = 3;

            await _sut.CreateAsync(Info(), Seller);

            var o = _order.Object;
            Assert.Equal(3, o.ProductId);
            Assert.Equal("ASSIN-01", o.ProductCode);
            Assert.Equal("Clube", o.ProductName);
            Assert.Equal("Clube", o.Description);
            Assert.Equal(20m, o.DeliveryAmount);
            Assert.Equal(ProductCommissionTypeEnum.Percent, o.CommissionType);
            Assert.Equal(10m, o.CommissionValue);
            Assert.True(o.IsDonation);
            Assert.Equal(ChargeFrequencyEnum.Quarterly, o.Frequency);
            Assert.Equal(120m, o.Amount);
        }

        [Fact]
        public async Task CreateAsync_SnapshotIsNotAffectedByLaterProductEdit()
        {
            _product.Object.Price = 100m;
            _product.Object.CommissionType = ProductCommissionTypeEnum.Fixed;
            _product.Object.CommissionValue = 7m;
            await _sut.CreateAsync(Info(), Seller);

            _product.Object.Name = "Outro nome";
            _product.Object.Code = "OUTRO";
            _product.Object.Price = 500m;
            _product.Object.DeliveryPrice = 50m;
            _product.Object.CommissionType = ProductCommissionTypeEnum.Percent;
            _product.Object.CommissionValue = 50m;

            Assert.Equal("CURSO-01", _order.Object.ProductCode);
            Assert.Equal("Curso Online", _order.Object.ProductName);
            Assert.Equal(100m, _order.Object.Amount);
            Assert.Equal(0m, _order.Object.DeliveryAmount);
            Assert.Equal(ProductCommissionTypeEnum.Fixed, _order.Object.CommissionType);
            Assert.Equal(7m, _order.Object.CommissionValue);
        }

        [Fact]
        public async Task CreateAsync_BimonthlySubscription_MapsFrequencyTwo()
        {
            _product.Object.ProductType = ProductTypeEnum.Subscription;
            _product.Object.Frequency = 2;

            await _sut.CreateAsync(Info(), Seller);

            Assert.Equal(ChargeFrequencyEnum.Bimonthly, _order.Object.Frequency);
        }

        [Theory]
        [InlineData(1, ChargeFrequencyEnum.Monthly)]
        [InlineData(2, ChargeFrequencyEnum.Bimonthly)]
        [InlineData(3, ChargeFrequencyEnum.Quarterly)]
        [InlineData(6, ChargeFrequencyEnum.Semiannual)]
        [InlineData(12, ChargeFrequencyEnum.Annual)]
        public async Task CreateAsync_Subscription_MapsEverySupportedFrequency(int months, ChargeFrequencyEnum expected)
        {
            _product.Object.ProductType = ProductTypeEnum.Subscription;
            _product.Object.Frequency = months;

            await _sut.CreateAsync(Info(), Seller);

            Assert.Equal(expected, _order.Object.Frequency);
        }

        [Fact]
        public async Task CreateAsync_Purchase_IgnoresStoredFrequencyAndIsOneTime()
        {
            _product.Object.ProductType = ProductTypeEnum.Purchase;
            _product.Object.Frequency = 0;

            await _sut.CreateAsync(Info(), Seller);

            Assert.Equal(ChargeFrequencyEnum.OneTime, _order.Object.Frequency);
        }

        [Fact]
        public async Task CreateAsync_RecurringWithPastStartDate_IsRejected()
        {
            _product.Object.ProductType = ProductTypeEnum.Subscription;
            _product.Object.Frequency = 1;

            await Rejected(Info(start: DateTime.Today.AddDays(-30)), "invalid_request");
        }

        [Fact]
        public async Task CreateAsync_FreePriceWithFixedCommissionAboveAmount_IsRejected()
        {
            _product = PaymentTestKit.NewProduct(price: null, delivery: 20m);
            _product.Object.CommissionType = ProductCommissionTypeEnum.Fixed;
            _product.Object.CommissionValue = 25m;
            var sut = Build(_product);

            // O limite é o valor informado (sem a entrega): 20 < 25, mesmo com 40 cobrados no total.
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => sut.CreateAsync(Info(amount: 20m), Seller));
            Assert.Equal("invalid_request", ex.Code);
            _order.Verify(o => o.Insert(It.IsAny<IOrderDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_FreePriceWithFixedCommissionEqualToAmount_IsAccepted()
        {
            _product = PaymentTestKit.NewProduct(price: null);
            _product.Object.CommissionType = ProductCommissionTypeEnum.Fixed;
            _product.Object.CommissionValue = 20m;
            var sut = Build(_product);

            await sut.CreateAsync(Info(amount: 20m), Seller);

            Assert.Equal(20m, _order.Object.Amount);
        }

        [Theory]
        [InlineData(4.99, 0, false)]
        [InlineData(0, 0, false)]
        [InlineData(5.00, 0, true)]
        [InlineData(5.01, 0, true)]
        [InlineData(1000, 0, true)]
        [InlineData(1.00, 4.00, true)]
        [InlineData(1.00, 3.99, false)]
        [InlineData(0, 5.00, true)]
        public async Task CreateAsync_FreePrice_EnforcesMinimumOnPricePlusDelivery(double amount, double delivery, bool accepted)
        {
            _product = PaymentTestKit.NewProduct(price: null, delivery: (decimal)delivery);
            var sut = Build(_product);

            if (accepted)
            {
                await sut.CreateAsync(Info(amount: (decimal)amount), Seller);
                Assert.Equal((decimal)amount + (decimal)delivery, _order.Object.Amount);
            }
            else
            {
                var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => sut.CreateAsync(Info(amount: (decimal)amount), Seller));
                Assert.Equal("amount_below_minimum", ex.Code);
                _order.Verify(o => o.Insert(It.IsAny<IOrderDomainFactory>()), Times.Never);
            }
        }

        [Fact]
        public async Task CreateAsync_FixedPriceBelowMinimumInProduct_IsRejected()
        {
            _product.Object.Price = 4.99m;
            await Rejected(Info(), "amount_below_minimum");
        }

        [Fact]
        public async Task CreateAsync_GatewayDisabled_StillFailsBeforeLookingUpProduct()
        {
            _gateway.SetupGet(g => g.IsEnabled).Returns(false);
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CreateAsync(Info(), Seller));
            Assert.Equal("payments_unavailable", ex.Code);
        }

        private ChargeService Build(Mock<IProductModel> product)
        {
            var membership = new Mock<IUserNetworkModel>();
            membership.SetupAllProperties();
            membership.Object.Role = UserRoleEnum.Seller;
            membership.Object.Status = UserNetworkStatusEnum.Active;
            var un = new Mock<IUserNetworkModel>();
            un.Setup(m => m.Get(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<IUserNetworkDomainFactory>()))
                .Returns((long _, long user, IUserNetworkDomainFactory __) => user == Seller ? membership.Object : null!);
            var unFactory = new Mock<IUserNetworkDomainFactory>();
            unFactory.Setup(f => f.BuildUserNetworkModel()).Returns(un.Object);
            return new ChargeService(PaymentTestKit.OrderFactory(_order).Object,
                PaymentTestKit.PaymentFactory(new List<Mock<IOrderPaymentModel>>()).Object, unFactory.Object,
                PaymentTestKit.ProductFactory(product).Object, new Mock<IUserService>().Object, _gateway.Object,
                _notification.Object, Options.Create(new PaymentsSettings { PublicBaseUrl = "https://monexup.test" }),
                new CapturingLogger<ChargeService>());
        }
    }
}
