using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Asaas;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IPaymentWebhookService
    {
        /// <summary>
        /// Registra o aviso (idempotente por id do evento) e processa. Nunca lança por falha de processamento: o erro
        /// fica no evento (processed_at nulo) para a conciliação refazer.
        /// </summary>
        Task ReceiveAsync(AsaasWebhookEvent webhookEvent, CancellationToken cancellationToken = default);

        /// <summary>Refaz um evento ainda não processado (conciliação). Lança em caso de falha.</summary>
        Task ProcessAsync(IPaymentEventModel paymentEvent, CancellationToken cancellationToken = default);
    }
}
