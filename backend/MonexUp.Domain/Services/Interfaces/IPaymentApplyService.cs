using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Asaas;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public enum PaymentApplyOutcome
    {
        /// <summary>Cobrança desconhecida (ex.: de outro sistema na mesma conta do provedor).</summary>
        NotFound = 0,
        NoChange = 1,
        Applied = 2,
        UnderReview = 3,
        Reversed = 4,
        Canceled = 5,
        Overdue = 6
    }

    public class PaymentApplyResult
    {
        public PaymentApplyOutcome Outcome { get; set; }
        public IOrderPaymentModel Payment { get; set; }
    }

    public class EnsureLocalResult
    {
        public IOrderPaymentModel Payment { get; set; }
        public bool Created { get; set; }
    }

    /// <summary>
    /// Aplica a situação de uma cobrança do provedor ao MonexUp: confere no provedor, marca como aplicada uma única
    /// vez, atualiza a cobrança e grava as comissões na mesma transação. Reverte no estorno/chargeback.
    /// </summary>
    public interface IPaymentApplyService
    {
        /// <summary>
        /// Confere a cobrança no provedor (nunca confia no corpo do aviso) e aplica. <paramref name="known"/> só é
        /// usado quando veio de uma chamada direta e autenticada à API do provedor.
        /// </summary>
        Task<PaymentApplyResult> ApplyAsync(string gatewayPaymentId, AsaasPaymentInfo known = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Garante a linha local da parcela (assinatura ou cobrança criada pelo MonexUp). Null se a cobrança do
        /// provedor não pertence a nenhuma cobrança do MonexUp.
        /// </summary>
        Task<EnsureLocalResult> EnsureLocalAsync(AsaasPaymentInfo remote, IOrderModel order = null, CancellationToken cancellationToken = default);
    }
}
