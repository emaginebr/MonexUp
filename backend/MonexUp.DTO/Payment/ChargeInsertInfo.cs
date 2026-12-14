using System;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.Payment
{
    /// <summary>Corpo de POST /Charge/create.</summary>
    public class ChargeInsertInfo
    {
        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }

        [JsonPropertyName("customerEmail")]
        public string CustomerEmail { get; set; }

        [JsonPropertyName("customerDocument")]
        public string CustomerDocument { get; set; }

        [JsonPropertyName("customerPhone")]
        public string CustomerPhone { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("frequency")]
        public ChargeFrequencyEnum Frequency { get; set; }

        [JsonPropertyName("startDate")]
        public DateTime? StartDate { get; set; }

        public override string ToString() => "ChargeInsertInfo(***)";
    }

    public class ChargeCreatedInfo
    {
        [JsonPropertyName("orderId")]
        public long OrderId { get; set; }

        [JsonPropertyName("publicCode")]
        public string PublicCode { get; set; }

        [JsonPropertyName("payUrl")]
        public string PayUrl { get; set; }
    }
}
