using MonexUp.Domain.Interfaces.Models;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    /// <summary>Emails ao pagador (link da cobrança e de novas parcelas) pelo serviço de email do MonexUp.</summary>
    public interface IPaymentNotificationService
    {
        /// <summary>
        /// Envia o link <c>/pay/{code}</c>. Melhor esforço: sem token de email ou com falha do serviço, só registra
        /// um aviso e devolve false.
        /// </summary>
        Task<bool> SendPayLinkAsync(IOrderModel order, CancellationToken cancellationToken = default);

        /// <summary>
        /// Avisa o pagador de uma nova parcela de recorrência (PIX/boleto, em aberto, que não seja a primeira).
        /// </summary>
        Task NotifyNewInstallmentAsync(IOrderPaymentModel payment, CancellationToken cancellationToken = default);
    }
}
