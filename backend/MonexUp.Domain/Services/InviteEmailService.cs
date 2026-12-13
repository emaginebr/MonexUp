using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.MailerSend;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.Domain.Impl.Services
{
    public class InviteEmailService : IInviteEmailService
    {
        private readonly IMailerSendAppService _mailerSend;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InviteEmailService> _logger;

        public InviteEmailService(IMailerSendAppService mailerSend, IConfiguration configuration,
            ILogger<InviteEmailService> logger)
        {
            _mailerSend = mailerSend;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendInviteAsync(string toEmail, string networkName, string networkSlug, string inviterName,
            string inviteToken, bool hasAccount, CancellationToken cancellationToken = default)
        {
            var baseUrl = _configuration["Invite:LinkBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning("Invite:LinkBaseUrl não configurado: email de convite não enviado.");
                return false;
            }

            var link = BuildInviteUrl(baseUrl, networkSlug, inviteToken, hasAccount);
            var network = string.IsNullOrWhiteSpace(networkName) ? "uma rede" : networkName;
            var inviter = string.IsNullOrWhiteSpace(inviterName) ? "Um gestor da rede" : inviterName;

            var subject = $"Você foi convidado para a rede {network}";
            var html =
                $"<p>Olá!</p>" +
                $"<p><strong>{WebUtility.HtmlEncode(inviter)}</strong> convidou você para participar da rede " +
                $"<strong>{WebUtility.HtmlEncode(network)}</strong> no MonexUp.</p>" +
                $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Aceitar o convite</a></p>" +
                $"<p>Se o botão não funcionar, copie e cole este endereço no navegador:<br>{WebUtility.HtmlEncode(link)}</p>";
            var text =
                $"Olá!\n\n{inviter} convidou você para participar da rede {network} no MonexUp.\n\n" +
                $"Aceite o convite em: {link}\n";

            try
            {
                var result = await _mailerSend.SendAsync(new MailerSendEmailInfo
                {
                    To = new List<MailerSendRecipientInfo> { new MailerSendRecipientInfo { Email = toEmail } },
                    Subject = subject,
                    Html = html,
                    Text = text,
                    Tags = new List<string> { "network-invite" }
                }, cancellationToken);
                return !result.AllSuppressed;
            }
            catch (MailerSendException ex)
            {
                // Sem token/corpo no log: só o tipo da falha.
                _logger.LogWarning(ex, "Falha ao enviar o email de convite (status {Status}); o convite foi criado normalmente.",
                    (int?)ex.StatusCode);
                return false;
            }
        }

        public static string BuildInviteUrl(string baseUrl, string networkSlug, string inviteToken, bool hasAccount)
        {
            var origin = baseUrl.Trim().TrimEnd('/');
            var token = Uri.EscapeDataString(inviteToken ?? string.Empty);
            return hasAccount
                ? $"{origin}/invite/accept?token={token}"
                : $"{origin}/{networkSlug}/new-seller?invite={token}";
        }
    }
}
