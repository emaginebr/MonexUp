using Moq;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Services
{
    public class PaymentWebhookServiceTest
    {
        private readonly Mock<IPaymentEventDomainFactory> _eventFactory = new();
        private readonly Mock<IPaymentEventModel> _event = new();
        private readonly Mock<IPaymentApplyService> _apply = new();
        private readonly Mock<IPaymentNotificationService> _notification = new();
        private readonly Mock<IAsaasAppService> _gateway = new();
        private readonly CapturingLogger<PaymentWebhookService> _logger = new();
        private readonly PaymentWebhookService _sut;

        public PaymentWebhookServiceTest()
        {
            _event.SetupAllProperties();
            _eventFactory.Setup(f => f.BuildPaymentEventModel()).Returns(_event.Object);
            _event.Setup(e => e.TryInsert(It.IsAny<IPaymentEventDomainFactory>())).Returns(true);
            _apply.Setup(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PaymentApplyResult { Outcome = PaymentApplyOutcome.Applied });
            _sut = new PaymentWebhookService(_eventFactory.Object, _apply.Object, _notification.Object, _gateway.Object, _logger);
        }

        private static AsaasWebhookEvent Evt(string type = "PAYMENT_RECEIVED", string id = "evt_1", string paymentId = "pay_1") =>
            new() { Id = id, Event = type, Payment = new AsaasPaymentInfo { Id = paymentId, Status = "RECEIVED", Value = 50m } };

        [Fact]
        public async Task ReceiveAsync_ShouldApplyAndMarkProcessed_WhenEventIsNew()
        {
            await _sut.ReceiveAsync(Evt());

            _apply.Verify(a => a.ApplyAsync("pay_1", null, It.IsAny<CancellationToken>()), Times.Once);
            _event.Verify(e => e.MarkProcessed(null, _eventFactory.Object), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldNotReprocess_WhenEventIsRepeated()
        {
            _event.Setup(e => e.TryInsert(It.IsAny<IPaymentEventDomainFactory>())).Returns(false);

            await _sut.ReceiveAsync(Evt());

            _apply.Verify(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()), Times.Never);
            _event.Verify(e => e.MarkProcessed(It.IsAny<string>(), It.IsAny<IPaymentEventDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldLeaveEventUnprocessedWithError_WhenApplyFails()
        {
            _apply.Setup(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            var ex = await Record.ExceptionAsync(() => _sut.ReceiveAsync(Evt()));

            Assert.Null(ex);
            _event.Verify(e => e.MarkProcessed("InvalidOperationException", _eventFactory.Object), Times.Once);
            _event.Verify(e => e.MarkProcessed(null, It.IsAny<IPaymentEventDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldNotThrow_WhenMarkingFailureAlsoFails()
        {
            _apply.Setup(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));
            _event.Setup(e => e.MarkProcessed(It.IsAny<string>(), It.IsAny<IPaymentEventDomainFactory>()))
                .Throws(new InvalidOperationException("db down"));

            var ex = await Record.ExceptionAsync(() => _sut.ReceiveAsync(Evt()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldNotThrow_WhenEventCannotBeRegistered()
        {
            _event.Setup(e => e.TryInsert(It.IsAny<IPaymentEventDomainFactory>())).Throws(new InvalidOperationException("db down"));

            var ex = await Record.ExceptionAsync(() => _sut.ReceiveAsync(Evt()));

            Assert.Null(ex);
            _apply.Verify(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldIgnore_WhenEventIsNullOrHasNoType()
        {
            await _sut.ReceiveAsync(null!);
            await _sut.ReceiveAsync(new AsaasWebhookEvent { Id = "evt", Event = "  " });

            _event.Verify(e => e.TryInsert(It.IsAny<IPaymentEventDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldIgnoreNonPaymentEvents()
        {
            await _sut.ReceiveAsync(Evt("SUBSCRIPTION_CREATED"));

            _apply.Verify(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_ShouldNotLogPayerData_WhenEventIsProcessedOrFails()
        {
            _apply.Setup(a => a.ApplyAsync(It.IsAny<string>(), It.IsAny<AsaasPaymentInfo>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("erro"));
            var evt = Evt();
            evt.Payment!.ExternalReference = "Cobranca de Maria da Silva CPF 52998224725";

            await _sut.ReceiveAsync(evt);

            Assert.DoesNotContain("52998224725", _logger.AllText);
            Assert.DoesNotContain("Maria da Silva", _logger.AllText);
        }
    }
}
