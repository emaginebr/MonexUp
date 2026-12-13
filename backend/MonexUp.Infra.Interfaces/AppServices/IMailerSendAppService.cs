using System.Threading;
using System.Threading.Tasks;
using MonexUp.DTO.MailerSend;

namespace MonexUp.Infra.Interfaces.AppServices
{
    public interface IMailerSendAppService
    {
        /// <summary>Envia um email. Lança MailerSendException em qualquer falha.</summary>
        Task<MailerSendResult> SendAsync(MailerSendEmailInfo email, CancellationToken cancellationToken = default);
    }
}
