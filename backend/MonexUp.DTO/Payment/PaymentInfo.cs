using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using MonexUp.DTO.Invoice;

namespace MonexUp.DTO.Payment
{
    public class CardDisplayInfo
    {
        [JsonPropertyName("brand")]
        public string Brand { get; set; }

        [JsonPropertyName("last4")]
        public string Last4 { get; set; }
    }

    /// <summary>Parcela de uma cobrança. Nunca expõe ids do provedor.</summary>
    public class PaymentInfo
    {
        [JsonPropertyName("paymentId")]
        public long PaymentId { get; set; }

        [JsonPropertyName("method")]
        public PaymentMethodEnum Method { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("paidAmount")]
        public decimal? PaidAmount { get; set; }

        [JsonPropertyName("dueDate")]
        public DateTime DueDate { get; set; }

        [JsonPropertyName("status")]
        public PaymentStatusEnum Status { get; set; }

        [JsonPropertyName("paidAt")]
        public DateTime? PaidAt { get; set; }

        [JsonPropertyName("card")]
        public CardDisplayInfo Card { get; set; }
    }

    /// <summary>Linha de POST /Billing/searchInvoices: PaymentInfo + dados da cobrança.</summary>
    public class PaymentListItemInfo : PaymentInfo
    {
        [JsonPropertyName("orderId")]
        public long OrderId { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("sellerName")]
        public string SellerName { get; set; }
    }

    /// <summary>Detalhe de uma parcela: PaymentInfo + dados da cobrança + comissões.</summary>
    public class PaymentDetailInfo : PaymentListItemInfo
    {
        [JsonPropertyName("fees")]
        public IList<InvoiceFeeInfo> Fees { get; set; } = new List<InvoiceFeeInfo>();
    }
}
