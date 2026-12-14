using MonexUp.DTO.Payment;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    /// <summary>Um cliente pagador por CPF/CNPJ, mantido no provedor e espelhado em monexup_payment_customers.</summary>
    public interface IPaymentCustomerService
    {
        /// <summary>
        /// Devolve o id do cliente no provedor (uso interno; nunca expor). Cria no provedor, sem notificações dele, se ainda
        /// não existir. Com <paramref name="verifyRemote"/> confere que o cliente ainda existe e o recria no 404.
        /// </summary>
        Task<string> EnsureAsync(PaymentCustomerRequest request, bool verifyRemote = false, CancellationToken cancellationToken = default);

        /// <summary>Descarta o cliente local e cria outro no provedor (usar quando uma cobrança acusa cliente inexistente).</summary>
        Task<string> RecreateAsync(PaymentCustomerRequest request, CancellationToken cancellationToken = default);
    }
}
