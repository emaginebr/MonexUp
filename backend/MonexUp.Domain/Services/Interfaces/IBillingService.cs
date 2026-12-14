using MonexUp.DTO.Invoice;
using MonexUp.DTO.Payment;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IBillingService
    {
        Task<StatementListPagedResult> SearchStatement(StatementSearchParam param, string token);

        /// <summary>
        /// Listagem paginada de parcelas por papel, para <c>POST /Billing/searchInvoices</c>.
        /// Administrator/NetworkManager veem toda a rede; Seller só as suas vendas; User só as dele.
        /// </summary>
        Task<InvoiceListPagedResult> SearchInvoicesAsync(InvoiceSearchParam param, long callerUserId, string token, CancellationToken ct = default);

        double GetBalance(long? networkId, long? userId);
        double GetAvailableBalance(long userId);

        /// <summary>Saldo de comissão de um membro numa rede. Sempre com o userId da sessão.</summary>
        MemberBalanceInfo GetMemberBalance(long networkId, long userId);

        /// <summary>Saldo próprio da rede (linhas com UserId nulo). O chamador confere que é gerente.</summary>
        MemberBalanceInfo GetNetworkBalance(long networkId);

        /// <summary>Detalhe de uma parcela com as comissões. Null se não existir, não for da rede ou o papel do chamador não a enxergar.</summary>
        Task<PaymentDetailInfo> GetPaymentDetailAsync(long networkId, long paymentId, long callerUserId, CancellationToken ct = default);
    }
}
