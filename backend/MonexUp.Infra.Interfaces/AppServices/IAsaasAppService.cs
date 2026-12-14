using System.Threading;
using System.Threading.Tasks;
using MonexUp.DTO.Asaas;

namespace MonexUp.Infra.Interfaces.AppServices
{
    /// <summary>
    /// Adaptador do provedor de pagamento (API REST v3, skill dotnet-asaas). Só o backend o usa;
    /// o nome e os ids do provedor nunca chegam ao usuário. Lança <see cref="AsaasException"/> em qualquer falha.
    /// </summary>
    public interface IAsaasAppService
    {
        /// <summary>Pagamento ligado (há chave configurada).</summary>
        bool IsEnabled { get; }

        // Clientes
        Task<AsaasCustomerInfo> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken cancellationToken = default);
        Task<AsaasCustomerInfo> FindCustomerByCpfCnpjAsync(string cpfCnpj, CancellationToken cancellationToken = default);
        /// <summary>Null quando o cliente não existe mais (404).</summary>
        Task<AsaasCustomerInfo> GetCustomerAsync(string customerId, CancellationToken cancellationToken = default);

        // Cobranças
        Task<AsaasPaymentInfo> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken cancellationToken = default);
        /// <summary>Null quando a cobrança não existe (404).</summary>
        Task<AsaasPaymentInfo> GetPaymentAsync(string paymentId, CancellationToken cancellationToken = default);
        Task<AsaasPixQrCodeInfo> GetPixQrCodeAsync(string paymentId, CancellationToken cancellationToken = default);
        /// <summary>Linha digitável do boleto.</summary>
        Task<AsaasBoletoInfo> GetBoletoAsync(string paymentId, CancellationToken cancellationToken = default);
        /// <summary>PDF do boleto, baixado do provedor para a API servir (nunca devolver a URL dele).</summary>
        Task<AsaasFileResult> GetBoletoPdfAsync(string paymentId, CancellationToken cancellationToken = default);
        Task<AsaasPaymentInfo> RefundPaymentAsync(string paymentId, AsaasRefundRequest request = null, CancellationToken cancellationToken = default);
        /// <summary>Cancela (remove) a cobrança no provedor.</summary>
        Task CancelPaymentAsync(string paymentId, CancellationToken cancellationToken = default);

        // Cartão
        Task<AsaasCreditCardResult> TokenizeCreditCardAsync(AsaasTokenizeCardRequest request, CancellationToken cancellationToken = default);

        // Assinaturas
        Task<AsaasSubscriptionInfo> CreateSubscriptionAsync(AsaasSubscriptionRequest request, CancellationToken cancellationToken = default);
        /// <summary>Parcelas geradas pela assinatura (conciliação).</summary>
        Task<AsaasListResponse<AsaasPaymentInfo>> ListSubscriptionPaymentsAsync(string subscriptionId, int offset = 0, int limit = 50, CancellationToken cancellationToken = default);
        Task<AsaasSubscriptionInfo> UpdateSubscriptionCreditCardAsync(string subscriptionId, AsaasSubscriptionCreditCardRequest request, CancellationToken cancellationToken = default);
        Task DeleteSubscriptionAsync(string subscriptionId, CancellationToken cancellationToken = default);
    }
}
