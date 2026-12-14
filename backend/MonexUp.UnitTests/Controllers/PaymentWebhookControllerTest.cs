using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using MonexUp.API.Controllers;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Settings;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Controllers
{
    public class PaymentWebhookControllerTest
    {
        private const string Token = "super-secret-webhook-token";

        private readonly Mock<IPaymentWebhookService> _service = new();
        private readonly CapturingLogger<PaymentWebhookController> _logger = new();

        private PaymentWebhookController Build(string body, string? token, string configuredToken = Token)
        {
            var controller = new PaymentWebhookController(_service.Object,
                Options.Create(new AsaasSettings { WebhookToken = configuredToken }), _logger);
            var http = new DefaultHttpContext();
            http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            if (token != null)
                http.Request.Headers[PaymentWebhookController.TOKEN_HEADER] = token;
            controller.ControllerContext = new ControllerContext { HttpContext = http };
            return controller;
        }

        private const string ValidBody = "{\"id\":\"evt_1\",\"event\":\"PAYMENT_RECEIVED\",\"payment\":{\"id\":\"pay_1\",\"status\":\"RECEIVED\",\"value\":50}}";

        [Theory]
        [InlineData("wrong-token")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Receive_ShouldReturn401WithoutProcessing_WhenTokenIsInvalid(string? token)
        {
            var controller = Build(ValidBody, token);

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<UnauthorizedResult>(result);
            _service.Verify(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Receive_ShouldReturn401_WhenServerTokenIsNotConfigured()
        {
            var controller = Build(ValidBody, "", configuredToken: "");

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<UnauthorizedResult>(result);
            _service.Verify(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Receive_ShouldReturn200AndForwardEvent_WhenTokenIsValid()
        {
            var controller = Build(ValidBody, Token);

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<OkResult>(result);
            _service.Verify(s => s.ReceiveAsync(
                It.Is<AsaasWebhookEvent>(e => e.Id == "evt_1" && e.Event == "PAYMENT_RECEIVED" && e.Payment!.Id == "pay_1"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Receive_ShouldReturn200_WhenServiceThrows()
        {
            _service.Setup(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));
            var controller = Build(ValidBody, Token);

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<OkResult>(result);
        }

        [Fact]
        public async Task Receive_ShouldReturn200WithoutProcessing_WhenBodyIsNotJson()
        {
            var controller = Build("not json {{{ CPF 52998224725", Token);

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<OkResult>(result);
            _service.Verify(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Receive_ShouldReturn200WithoutProcessing_WhenBodyExceedsLimit()
        {
            var controller = Build(new string('x', 300 * 1024), Token);

            var result = await controller.Receive(CancellationToken.None);

            Assert.IsType<OkResult>(result);
            _service.Verify(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Receive_ShouldNeverLogBodyOrToken_InAnyPath()
        {
            const string secretInBody = "52998224725-maria.da.silva@example.com";
            _service.Setup(s => s.ReceiveAsync(It.IsAny<AsaasWebhookEvent>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("falha"));

            await Build("{ invalid " + secretInBody, Token).Receive(CancellationToken.None);
            await Build("{\"event\":\"PAYMENT_RECEIVED\",\"payment\":{\"id\":\"pay_1\",\"description\":\"" + secretInBody + "\"}}", Token)
                .Receive(CancellationToken.None);
            await Build(ValidBody, "bad-" + Token).Receive(CancellationToken.None);

            Assert.DoesNotContain(secretInBody, _logger.AllText);
            Assert.DoesNotContain("52998224725", _logger.AllText);
            Assert.DoesNotContain(Token, _logger.AllText);
        }
    }
}
