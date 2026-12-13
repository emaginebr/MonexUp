using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IInviteEmailService
    {
        /// <summary>
        /// Envia o link do convite ao convidado. Best-effort: nunca lança (falhas e configuração
        /// ausente são registradas em log). Retorna true se o email foi aceito pelo provedor.
        /// </summary>
        Task<bool> SendInviteAsync(string toEmail, string networkName, string networkSlug, string inviterName,
            string inviteToken, bool hasAccount, CancellationToken cancellationToken = default);
    }
}
