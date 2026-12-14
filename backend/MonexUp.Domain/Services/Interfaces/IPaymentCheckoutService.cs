using MonexUp.DTO.Asaas;
using MonexUp.DTO.Payment;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    /// <summary>Página pública de pagamento (anônima, pelo código da cobrança).</summary>
    public interface IPaymentCheckoutService
    {
        Task<PublicChargeInfo> GetAsync(string publicCode, CancellationToken cancellationToken = default);

        Task<PaymentCheckoutInfo> CheckoutAsync(string publicCode, PaymentCheckoutRequest request, string remoteIp, CancellationToken cancellationToken = default);

        /// <summary>Só lê do banco.</summary>
        PaymentStatusInfo GetStatus(string publicCode);

        Task<AsaasFileResult> GetBoletoPdfAsync(string publicCode, long paymentId, CancellationToken cancellationToken = default);

        Task<CardDisplayInfo> ChangeCardAsync(string publicCode, ChangeCardRequest request, string remoteIp, CancellationToken cancellationToken = default);
    }
}
