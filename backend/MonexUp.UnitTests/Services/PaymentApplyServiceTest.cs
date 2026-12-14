using Moq;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Services
{
    public class PaymentApplyServiceTest
    {
        private const string GatewayId = "pay_abc123";

        private readonly Mock<IAsaasAppService> _gateway = new();
        private readonly Mock<IBillingFeeService> _fees = new();
        private readonly CapturingLogger<PaymentApplyService> _logger = new();
        private readonly List<Mock<IOrderPaymentModel>> _store = new();
        private readonly Mock<IOrderPaymentModel> _prototype = new();
        private Mock<IOrderModel> _order = null!;
        private Mock<IOrderPaymentModel> _payment = null!;
        private PaymentApplyService _sut = null!;

        private void Build(ChargeFrequencyEnum frequency = ChargeFrequencyEnum.OneTime, PaymentMethodEnum method = PaymentMethodEnum.Pix, decimal amount = 50m)
        {
            _order = PaymentTestKit.NewOrder(frequency: frequency, amount: amount);
            _order.Object.GatewaySubscriptionId = frequency == ChargeFrequencyEnum.OneTime ? null : "sub_xyz";
            _payment = PaymentTestKit.NewPayment(1, GatewayId, _order.Object.OrderId, method, amount: amount);
            _store.Add(_payment);

            // TryMarkApplied é um UPDATE atômico: só o primeiro chamador ganha, e AppliedAt passa a existir no banco.
            _prototype.Setup(x => x.TryMarkApplied(It.IsAny<long>(), It.IsAny<DateTime>(), It.IsAny<IOrderPaymentDomainFactory>()))
                .Returns((long id, DateTime at, IOrderPaymentDomainFactory _) =>
                {
                    var p = _store.First(s => s.Object.PaymentId == id).Object;
                    if (p.AppliedAt.HasValue) return false;
                    p.AppliedAt = at;
                    return true;
                });

            var paymentFactory = PaymentTestKit.PaymentFactory(_store, _prototype);
            var orderFactory = PaymentTestKit.OrderFactory(_order);
            _sut = new PaymentApplyService(orderFactory.Object, paymentFactory.Object, _gateway.Object, _fees.Object,
                PaymentTestKit.UnitOfWork().Object, _logger);
        }

        private static AsaasPaymentInfo Remote(string status, decimal value = 50m) =>
            new() { Id = GatewayId, Status = status, Value = value, BillingType = AsaasBillingType.PIX };

        [Fact]
        public async Task ApplyAsync_ShouldConsultProvider_WhenNoKnownPaymentIsGiven()
        {
            Build();
            _gateway.Setup(g => g.GetPaymentAsync(GatewayId, It.IsAny<CancellationToken>())).ReturnsAsync(Remote(AsaasPaymentStatus.RECEIVED));

            var result = await _sut.ApplyAsync(GatewayId);

            Assert.Equal(PaymentApplyOutcome.Applied, result.Outcome);
            _gateway.Verify(g => g.GetPaymentAsync(GatewayId, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ApplyAsync_ShouldNotApply_WhenProviderStatusIsPending()
        {
            Build();
            _gateway.Setup(g => g.GetPaymentAsync(GatewayId, It.IsAny<CancellationToken>())).ReturnsAsync(Remote(AsaasPaymentStatus.PENDING));

            var result = await _sut.ApplyAsync(GatewayId);

            Assert.Equal(PaymentApplyOutcome.NoChange, result.Outcome);
            Assert.Equal(PaymentStatusEnum.Pending, _payment.Object.Status);
            Assert.Equal(OrderStatusEnum.Pending, _order.Object.Status);
            _fees.Verify(f => f.RecordFeesForPayment(It.IsAny<long>()), Times.Never);
        }

        [Fact]
        public async Task ApplyAsync_ShouldReturnNotFound_WhenPaymentIsUnknownAndProviderHasNoOrder()
        {
            Build();
            _gateway.Setup(g => g.GetPaymentAsync("pay_other", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AsaasPaymentInfo { Id = "pay_other", Status = AsaasPaymentStatus.RECEIVED, Value = 50m, BillingType = AsaasBillingType.PIX });

            var result = await _sut.ApplyAsync("pay_other");

            Assert.Equal(PaymentApplyOutcome.NotFound, result.Outcome);
            _fees.Verify(f => f.RecordFeesForPayment(It.IsAny<long>()), Times.Never);
        }

        [Fact]
        public async Task ApplyAsync_ShouldMarkOneTimeOrderAsPaid_WhenAmountMatches()
        {
            Build();

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED));

            Assert.Equal(PaymentApplyOutcome.Applied, result.Outcome);
            Assert.Equal(PaymentStatusEnum.Paid, _payment.Object.Status);
            Assert.Equal(50m, _payment.Object.PaidAmount);
            Assert.NotNull(_payment.Object.AppliedAt);
            Assert.Equal(OrderStatusEnum.Paid, _order.Object.Status);
            _fees.Verify(f => f.RecordFeesForPayment(_payment.Object.PaymentId), Times.Once);
        }

        [Theory]
        [InlineData(ChargeFrequencyEnum.Monthly)]
        [InlineData(ChargeFrequencyEnum.Quarterly)]
        [InlineData(ChargeFrequencyEnum.Annual)]
        public async Task ApplyAsync_ShouldMarkRecurringOrderAsActive_WhenAmountMatches(ChargeFrequencyEnum frequency)
        {
            Build(frequency);

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.CONFIRMED));

            Assert.Equal(PaymentApplyOutcome.Applied, result.Outcome);
            Assert.Equal(OrderStatusEnum.Active, _order.Object.Status);
            _fees.Verify(f => f.RecordFeesForPayment(_payment.Object.PaymentId), Times.Once);
        }

        [Fact]
        public async Task ApplyAsync_ShouldNotDuplicateCommission_WhenCalledTwice()
        {
            Build();
            var remote = Remote(AsaasPaymentStatus.RECEIVED);

            var first = await _sut.ApplyAsync(GatewayId, remote);
            var second = await _sut.ApplyAsync(GatewayId, remote);

            Assert.Equal(PaymentApplyOutcome.Applied, first.Outcome);
            Assert.Equal(PaymentApplyOutcome.NoChange, second.Outcome);
            _fees.Verify(f => f.RecordFeesForPayment(It.IsAny<long>()), Times.Once);
        }

        [Fact]
        public async Task ApplyAsync_ShouldNotRecordCommission_WhenAnotherCallerAlreadyMarkedApplied()
        {
            // Corrida: o registro lido ainda não tinha AppliedAt, mas o UPDATE atômico perdeu para outro processo.
            Build();
            _prototype.Setup(x => x.TryMarkApplied(It.IsAny<long>(), It.IsAny<DateTime>(), It.IsAny<IOrderPaymentDomainFactory>()))
                .Returns(false);

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED));

            Assert.Equal(PaymentApplyOutcome.NoChange, result.Outcome);
            _fees.Verify(f => f.RecordFeesForPayment(It.IsAny<long>()), Times.Never);
            Assert.Equal(OrderStatusEnum.Pending, _order.Object.Status);
        }

        [Theory]
        [InlineData(49.99)]
        [InlineData(50.01)]
        [InlineData(1)]
        public async Task ApplyAsync_ShouldPutOrderUnderReviewWithoutCommission_WhenPaidAmountDiffers(double paid)
        {
            Build();

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED, (decimal)paid));

            Assert.Equal(PaymentApplyOutcome.UnderReview, result.Outcome);
            Assert.Equal(PaymentStatusEnum.UnderReview, _payment.Object.Status);
            Assert.Equal(OrderStatusEnum.UnderReview, _order.Object.Status);
            Assert.Null(_payment.Object.AppliedAt);
            _fees.Verify(f => f.RecordFeesForPayment(It.IsAny<long>()), Times.Never);
        }

        [Theory]
        [InlineData(AsaasPaymentStatus.REFUNDED)]
        [InlineData(AsaasPaymentStatus.CHARGEBACK_REQUESTED)]
        public async Task ApplyAsync_ShouldRefundAndReverseCommission_WhenPaymentWasApplied(string status)
        {
            Build();
            await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED));

            var result = await _sut.ApplyAsync(GatewayId, Remote(status));

            Assert.Equal(PaymentApplyOutcome.Reversed, result.Outcome);
            Assert.Equal(PaymentStatusEnum.Refunded, _payment.Object.Status);
            Assert.Equal(OrderStatusEnum.Refunded, _order.Object.Status);
            Assert.NotNull(_payment.Object.ReversedAt);
            _fees.Verify(f => f.ReversePayment(_payment.Object.PaymentId, 50m, 50m), Times.Once);
        }

        [Fact]
        public async Task ApplyAsync_ShouldReverseCommissionOnce_WhenRefundIsReceivedTwice()
        {
            Build();
            await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED));
            await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.REFUNDED));

            var again = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.REFUNDED));

            Assert.Equal(PaymentApplyOutcome.NoChange, again.Outcome);
            _fees.Verify(f => f.ReversePayment(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal>()), Times.Once);
        }

        [Fact]
        public async Task ApplyAsync_ShouldNotReverseCommission_WhenRefundedPaymentWasNeverApplied()
        {
            Build();

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.REFUNDED));

            Assert.Equal(PaymentApplyOutcome.Reversed, result.Outcome);
            _fees.Verify(f => f.ReversePayment(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<decimal>()), Times.Never);
        }

        [Fact]
        public async Task ApplyAsync_ShouldCancelProviderSubscription_WhenRecurringPaymentIsRefunded()
        {
            Build(ChargeFrequencyEnum.Monthly);
            await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.RECEIVED));

            await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.REFUNDED));

            _gateway.Verify(g => g.DeleteSubscriptionAsync("sub_xyz", It.IsAny<CancellationToken>()), Times.Once);
            Assert.NotNull(_order.Object.CanceledAt);
        }

        [Fact]
        public async Task ApplyAsync_ShouldMarkPaymentOverdue_WhenProviderReportsOverdue()
        {
            Build();

            var result = await _sut.ApplyAsync(GatewayId, Remote(AsaasPaymentStatus.OVERDUE));

            Assert.Equal(PaymentApplyOutcome.Overdue, result.Outcome);
            Assert.Equal(PaymentStatusEnum.Overdue, _payment.Object.Status);
            Assert.Equal(OrderStatusEnum.Overdue, _order.Object.Status);
        }

        [Fact]
        public async Task ApplyAsync_ShouldStoreOnlyLast4AndBrand_WhenCardPaymentIsApplied()
        {
            Build(method: PaymentMethodEnum.CreditCard);
            var remote = Remote(AsaasPaymentStatus.CONFIRMED);
            remote.BillingType = AsaasBillingType.CREDIT_CARD;
            remote.CreditCard = new AsaasCreditCardResult { CreditCardNumber = "4111111111111111", CreditCardBrand = "VISA", CreditCardToken = "tok-secret-token" };

            await _sut.ApplyAsync(GatewayId, remote);

            Assert.Equal("1111", _payment.Object.CardLast4);
            Assert.Equal("1111", _order.Object.CardLast4);
            var stored = PaymentTestKit.Dump(_payment.Object) + PaymentTestKit.Dump(_order.Object);
            Assert.DoesNotContain("4111111111111111", stored);
            Assert.DoesNotContain("tok-secret-token", stored);
            Assert.DoesNotContain("4111111111111111", _logger.AllText);
            Assert.DoesNotContain("tok-secret-token", _logger.AllText);
        }
    }
}
