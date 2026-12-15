using Microsoft.Extensions.Options;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Settings;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Services
{
    public class ChargeServiceTest
    {
        private const long Creator = 7;
        private const long Stranger = 99;

        private readonly Mock<IAsaasAppService> _gateway = new();
        private readonly Mock<IPaymentNotificationService> _notification = new();
        private readonly Mock<IUserNetworkModel> _membership = new();
        private readonly Mock<IOrderModel> _order;
        private readonly Mock<IProductModel> _product = PaymentTestKit.NewProduct();
        private readonly ChargeService _sut;

        public ChargeServiceTest()
        {
            _gateway.SetupGet(g => g.IsEnabled).Returns(true);
            _order = PaymentTestKit.NewOrder();
            _order.Object.SellerId = Creator;
            _order.Setup(o => o.Insert(It.IsAny<IOrderDomainFactory>())).Returns(_order.Object);

            var userNetworkModel = new Mock<IUserNetworkModel>();
            userNetworkModel.Setup(m => m.Get(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<IUserNetworkDomainFactory>()))
                .Returns((long network, long user, IUserNetworkDomainFactory _) => user == Stranger ? _membership.Object : null!);
            var userNetworkFactory = new Mock<IUserNetworkDomainFactory>();
            userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(userNetworkModel.Object);

            var paymentFactory = PaymentTestKit.PaymentFactory(new List<Mock<IOrderPaymentModel>>());

            _sut = new ChargeService(PaymentTestKit.OrderFactory(_order).Object, paymentFactory.Object, userNetworkFactory.Object,
                PaymentTestKit.ProductFactory(_product).Object, new Mock<IUserService>().Object, _gateway.Object, _notification.Object,
                Options.Create(new PaymentsSettings { PublicBaseUrl = "https://monexup.test" }), new CapturingLogger<ChargeService>());
        }

        private void StrangerIs(UserRoleEnum role, UserNetworkStatusEnum status = UserNetworkStatusEnum.Active)
        {
            _membership.SetupAllProperties();
            _membership.Object.Role = role;
            _membership.Object.Status = status;
        }

        [Fact]
        public async Task CancelAsync_ShouldCancel_WhenCallerIsCreator()
        {
            var status = await _sut.CancelAsync(10, Creator, false);

            Assert.Equal(OrderStatusEnum.Canceled.ToWire(), status);
            Assert.Equal(OrderStatusEnum.Canceled, _order.Object.Status);
            Assert.NotNull(_order.Object.CanceledAt);
        }

        [Theory]
        [InlineData(UserRoleEnum.NetworkManager)]
        [InlineData(UserRoleEnum.Administrator)]
        public async Task CancelAsync_ShouldCancel_WhenCallerIsActiveNetworkManager(UserRoleEnum role)
        {
            StrangerIs(role);

            var status = await _sut.CancelAsync(10, Stranger, false);

            Assert.Equal(OrderStatusEnum.Canceled.ToWire(), status);
        }

        [Fact]
        public async Task CancelAsync_ShouldCancel_WhenCallerIsGlobalAdminWithoutMembership()
        {
            var status = await _sut.CancelAsync(10, Stranger, true);

            Assert.Equal(OrderStatusEnum.Canceled.ToWire(), status);
        }

        [Theory]
        [InlineData(UserRoleEnum.User, UserNetworkStatusEnum.Active)]
        [InlineData(UserRoleEnum.Seller, UserNetworkStatusEnum.Active)]
        [InlineData(UserRoleEnum.NetworkManager, UserNetworkStatusEnum.Inactive)]
        [InlineData(UserRoleEnum.NetworkManager, UserNetworkStatusEnum.Blocked)]
        [InlineData(UserRoleEnum.Administrator, UserNetworkStatusEnum.WaitForApproval)]
        public async Task CancelAsync_ShouldBeForbidden_WhenCallerIsOtherMember(UserRoleEnum role, UserNetworkStatusEnum status)
        {
            StrangerIs(role, status);

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CancelAsync(10, Stranger, false));

            Assert.Equal("forbidden", ex.Code);
            Assert.NotEqual(OrderStatusEnum.Canceled, _order.Object.Status);
        }

        [Fact]
        public async Task CancelAsync_ShouldBeForbidden_WhenCallerHasNoMembership()
        {
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CancelAsync(10, Stranger, false));

            Assert.Equal("forbidden", ex.Code);
            _gateway.Verify(g => g.CancelPaymentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CancelAsync_ShouldThrowNotFound_WhenOrderDoesNotExist()
        {
            _order.Setup(o => o.GetById(It.IsAny<long>(), It.IsAny<IOrderDomainFactory>())).Returns((IOrderModel)null!);

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CancelAsync(10, Creator, false));

            Assert.Equal("not_found", ex.Code);
        }

        [Fact]
        public async Task ResendAsync_ShouldBeForbidden_WhenCallerIsOther()
        {
            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.ResendAsync(10, Stranger, false));

            Assert.Equal("forbidden", ex.Code);
            _notification.Verify(n => n.SendPayLinkAsync(It.IsAny<IOrderModel>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CancelAsync_ShouldThrowAlreadyPaid_WhenOneTimeOrderIsPaid()
        {
            _order.Object.Status = OrderStatusEnum.Paid;

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CancelAsync(10, Creator, false));

            Assert.Equal("already_paid", ex.Code);
        }

        [Fact]
        public async Task CreateAsync_ShouldThrowPaymentsUnavailable_WhenKeyIsMissing()
        {
            _gateway.SetupGet(g => g.IsEnabled).Returns(false);

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CreateAsync(new ChargeInsertInfo(), Creator));

            Assert.Equal("payments_unavailable", ex.Code);
        }
    }
}
