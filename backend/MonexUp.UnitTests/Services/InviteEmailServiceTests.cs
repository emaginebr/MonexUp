using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using MonexUp.Domain.Impl.Services;
using MonexUp.DTO.MailerSend;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    public class InviteEmailServiceTests
    {
        private readonly Mock<IMailerSendAppService> _mail = new();

        private InviteEmailService Build(string? baseUrl)
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Invite:LinkBaseUrl"] = baseUrl })
                .Build();
            return new InviteEmailService(_mail.Object, cfg, new Mock<ILogger<InviteEmailService>>().Object);
        }

        [Fact]
        public async Task Send_ExistingAccount_UsesAcceptLinkAndEncodesHtml()
        {
            MailerSendEmailInfo? sent = null;
            _mail.Setup(m => m.SendAsync(It.IsAny<MailerSendEmailInfo>(), It.IsAny<CancellationToken>()))
                .Callback<MailerSendEmailInfo, CancellationToken>((e, _) => sent = e)
                .ReturnsAsync(new MailerSendResult { MessageId = "m" });

            var ok = await Build("http://localhost:3000/").SendInviteAsync("a@b.com", "Rede <b>", "rede", "Ana", "tk", true);

            Assert.True(ok);
            Assert.Contains("http://localhost:3000/invite/accept?token=tk", sent!.Text);
            Assert.DoesNotContain("<b>", sent.Html);
            Assert.Equal("a@b.com", sent.To[0].Email);
        }

        [Fact]
        public async Task Send_NewUser_UsesRegistrationLink()
        {
            MailerSendEmailInfo? sent = null;
            _mail.Setup(m => m.SendAsync(It.IsAny<MailerSendEmailInfo>(), It.IsAny<CancellationToken>()))
                .Callback<MailerSendEmailInfo, CancellationToken>((e, _) => sent = e)
                .ReturnsAsync(new MailerSendResult());
            await Build("http://x").SendInviteAsync("a@b.com", "R", "rede", null, "tk", false);
            Assert.Contains("http://x/rede/new-seller?invite=tk", sent!.Text);
        }

        [Fact]
        public async Task Send_ProviderFailure_ReturnsFalseWithoutThrowing()
        {
            _mail.Setup(m => m.SendAsync(It.IsAny<MailerSendEmailInfo>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new MailerSendException("down"));
            Assert.False(await Build("http://x").SendInviteAsync("a@b.com", "R", "rede", "A", "tk", true));
        }

        [Fact]
        public async Task Send_MissingBaseUrl_SkipsSending()
        {
            Assert.False(await Build(null).SendInviteAsync("a@b.com", "R", "rede", "A", "tk", true));
            _mail.VerifyNoOtherCalls();
        }
    }
}
