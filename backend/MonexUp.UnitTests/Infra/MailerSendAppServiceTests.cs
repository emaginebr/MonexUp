using System.Net;
using System.Text;
using DB.Infra.AppServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using MonexUp.DTO.MailerSend;
using MonexUp.DTO.Settings;

namespace MonexUp.UnitTests.Infra
{
    public class MailerSendAppServiceTests
    {
        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
            public HttpRequestMessage? Last { get; private set; }
            public string? Body { get; private set; }
            public int Calls { get; private set; }
            public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Calls++;
                Last = request;
                Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
                return _respond(request);
            }
        }

        private static MailerSendAppService Build(FakeHandler handler, string token = "tok")
        {
            var factory = new Mock<IHttpClientFactory>();
            factory.Setup(f => f.CreateClient(MailerSendAppService.HTTP_CLIENT_NAME))
                .Returns(() => new HttpClient(handler) { BaseAddress = new Uri("https://api.mailersend.com/v1/") });
            var settings = new MailerSendSettings { ApiToken = token, FromEmail = "noreply@x.com", FromName = "MonexUp" };
            return new MailerSendAppService(factory.Object, Options.Create(settings), new Mock<ILogger<MailerSendAppService>>().Object);
        }

        private static MailerSendEmailInfo Email() => new()
        {
            To = new() { new MailerSendRecipientInfo { Email = "a@b.com" } },
            Subject = "s",
            Html = "<p>x</p>"
        };

        [Fact]
        public async Task Send_Accepted_ReadsMessageIdAndFillsSender()
        {
            var handler = new FakeHandler(_ =>
            {
                var r = new HttpResponseMessage(HttpStatusCode.Accepted);
                r.Headers.Add("x-message-id", "m1");
                return r;
            });
            var result = await Build(handler).SendAsync(Email());

            Assert.Equal("m1", result.MessageId);
            Assert.Equal("https://api.mailersend.com/v1/email", handler.Last!.RequestUri!.ToString());
            Assert.Equal("Bearer", handler.Last.Headers.Authorization!.Scheme);
            Assert.Contains("\"from\":{\"email\":\"noreply@x.com\"", handler.Body);
            Assert.DoesNotContain("null", handler.Body);
        }

        [Fact]
        public async Task Send_EmptyToken_ThrowsWithoutCallingHandler()
        {
            var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
            await Assert.ThrowsAsync<MailerSendException>(() => Build(handler, "").SendAsync(Email()));
            Assert.Equal(0, handler.Calls);
        }

        [Fact]
        public async Task Send_422_ExposesFieldErrors()
        {
            var handler = new FakeHandler(_ => new HttpResponseMessage((HttpStatusCode)422)
            {
                Content = new StringContent("{\"message\":\"invalid\",\"errors\":{\"to.0.email\":[\"bad\"]}}", Encoding.UTF8, "application/json")
            });
            var ex = await Assert.ThrowsAsync<MailerSendException>(() => Build(handler).SendAsync(Email()));
            Assert.Equal((HttpStatusCode)422, ex.StatusCode);
            Assert.True(ex.Errors.ContainsKey("to.0.email"));
            Assert.False(ex.IsTransient);
        }

        [Fact]
        public async Task Send_429_IsTransientWithRetryAfter()
        {
            var handler = new FakeHandler(_ =>
            {
                var r = new HttpResponseMessage((HttpStatusCode)429)
                {
                    Content = new StringContent("{\"message\":\"too many #MS42903\"}", Encoding.UTF8, "application/json")
                };
                r.Headers.Add("retry-after", "7");
                return r;
            });
            var ex = await Assert.ThrowsAsync<MailerSendException>(() => Build(handler).SendAsync(Email()));
            Assert.True(ex.IsTransient);
            Assert.Equal(7, ex.RetryAfterSeconds);
        }

        [Fact]
        public async Task Send_AllSuppressed_FlagsResult()
        {
            var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("{\"message\":\"m\",\"warnings\":[{\"type\":\"ALL_SUPPRESSED\",\"recipients\":[{\"email\":\"a@b.com\"}]}]}", Encoding.UTF8, "application/json")
            });
            var result = await Build(handler).SendAsync(Email());
            Assert.True(result.AllSuppressed);
            Assert.Contains("a@b.com", result.SuppressedRecipients);
        }
    }
}
