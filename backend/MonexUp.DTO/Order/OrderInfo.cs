using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using MonexUp.DTO.Payment;

namespace MonexUp.DTO.Order
{
    /// <summary>Cobrança (contracts/api.md). Nunca expõe ids do provedor.</summary>
    public class OrderInfo
    {
        [JsonPropertyName("orderId")]
        public long OrderId { get; set; }
        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }
        [JsonPropertyName("sellerId")]
        public long? SellerId { get; set; }
        [JsonPropertyName("sellerName")]
        public string SellerName { get; set; }
        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }
        [JsonPropertyName("customerEmail")]
        public string CustomerEmail { get; set; }
        [JsonPropertyName("customerDocumentMasked")]
        public string CustomerDocumentMasked { get; set; }
        [JsonPropertyName("description")]
        public string Description { get; set; }
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }
        [JsonPropertyName("frequency")]
        public ChargeFrequencyEnum Frequency { get; set; }
        [JsonPropertyName("startDate")]
        public DateTime StartDate { get; set; }
        [JsonPropertyName("status")]
        public OrderStatusEnum Status { get; set; }
        [JsonPropertyName("paymentMethod")]
        public PaymentMethodEnum? PaymentMethod { get; set; }
        [JsonPropertyName("card")]
        public CardDisplayInfo Card { get; set; }
        [JsonPropertyName("payUrl")]
        public string PayUrl { get; set; }
        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; }
        [JsonPropertyName("nextDueDate")]
        public DateTime? NextDueDate { get; set; }
        [JsonPropertyName("productId")]
        public long? ProductId { get; set; }
        [JsonPropertyName("productCode")]
        public string ProductCode { get; set; }
        [JsonPropertyName("productName")]
        public string ProductName { get; set; }
        [JsonPropertyName("deliveryAmount")]
        public decimal DeliveryAmount { get; set; }
        [JsonPropertyName("isDonation")]
        public bool IsDonation { get; set; }
        /// <summary>Preenchido só no getById.</summary>
        [JsonPropertyName("payments")]
        public IList<PaymentInfo> Payments { get; set; }
    }
}
