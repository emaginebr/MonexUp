using System.Collections.Generic;
using System.Text.Json.Serialization;
using MonexUp.DTO.Payment;

namespace MonexUp.DTO.Invoice
{
    /// <summary>Resposta de POST /Billing/searchInvoices.</summary>
    public class InvoiceListPagedResult
    {
        [JsonPropertyName("invoices")]
        public IList<PaymentListItemInfo> Invoices { get; set; }

        [JsonPropertyName("pageNum")]
        public int PageNum { get; set; }

        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; }

        [JsonPropertyName("totalCount")]
        public int TotalCount { get; set; }

        [JsonPropertyName("totalPages")]
        public int TotalPages { get; set; }

        [JsonPropertyName("pageCount")]
        public int PageCount { get; set; }
    }
}
