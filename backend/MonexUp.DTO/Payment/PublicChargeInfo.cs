using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.Payment
{
    public class PixCheckoutInfo
    {
        [JsonPropertyName("qrCodeImage")]
        public string QrCodeImage { get; set; }

        [JsonPropertyName("copyPaste")]
        public string CopyPaste { get; set; }

        [JsonPropertyName("expiresAt")]
        public DateTime? ExpiresAt { get; set; }
    }

    public class BoletoCheckoutInfo
    {
        [JsonPropertyName("line")]
        public string Line { get; set; }

        /// <summary>Rota da própria API que serve o PDF (nunca URL do provedor).</summary>
        [JsonPropertyName("pdfUrl")]
        public string PdfUrl { get; set; }
    }

    /// <summary>Parcela corrente exibida na página pública.</summary>
    public class CurrentPaymentInfo
    {
        [JsonPropertyName("paymentId")]
        public long PaymentId { get; set; }

        [JsonPropertyName("method")]
        public string Method { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("dueDate")]
        public DateTime DueDate { get; set; }

        [JsonPropertyName("pix")]
        public PixCheckoutInfo Pix { get; set; }

        [JsonPropertyName("boleto")]
        public BoletoCheckoutInfo Boleto { get; set; }
    }

    /// <summary>Resposta de GET /pay/{code}.</summary>
    public class PublicChargeInfo
    {
        [JsonPropertyName("networkName")]
        public string NetworkName { get; set; }

        [JsonPropertyName("sellerName")]
        public string SellerName { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("frequency")]
        public ChargeFrequencyEnum Frequency { get; set; }

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("paymentsEnabled")]
        public bool PaymentsEnabled { get; set; }

        [JsonPropertyName("allowedMethods")]
        public IList<string> AllowedMethods { get; set; } = new List<string>();

        [JsonPropertyName("lockedMethod")]
        public string LockedMethod { get; set; }

        [JsonPropertyName("card")]
        public CardDisplayInfo Card { get; set; }

        [JsonPropertyName("nextDueDate")]
        public DateTime? NextDueDate { get; set; }

        [JsonPropertyName("current")]
        public CurrentPaymentInfo Current { get; set; }

        [JsonPropertyName("productName")]
        public string ProductName { get; set; }

        [JsonPropertyName("productDescription")]
        public string ProductDescription { get; set; }

        [JsonPropertyName("productImageUrl")]
        public string ProductImageUrl { get; set; }

        /// <summary>Valor do produto sem a entrega (amount - deliveryAmount).</summary>
        [JsonPropertyName("productAmount")]
        public decimal? ProductAmount { get; set; }

        [JsonPropertyName("deliveryAmount")]
        public decimal? DeliveryAmount { get; set; }

        [JsonPropertyName("isDonation")]
        public bool? IsDonation { get; set; }
    }

    /// <summary>Cartão enviado no checkout. Nunca gravar nem logar.</summary>
    public class CheckoutCardInfo
    {
        [JsonPropertyName("holderName")]
        public string HolderName { get; set; }

        [JsonPropertyName("number")]
        public string Number { get; set; }

        [JsonPropertyName("expiryMonth")]
        public string ExpiryMonth { get; set; }

        [JsonPropertyName("expiryYear")]
        public string ExpiryYear { get; set; }

        [JsonPropertyName("ccv")]
        public string Ccv { get; set; }

        public override string ToString() => "CheckoutCardInfo(***)";
    }

    public class CheckoutHolderInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; }

        [JsonPropertyName("document")]
        public string Document { get; set; }

        [JsonPropertyName("postalCode")]
        public string PostalCode { get; set; }

        [JsonPropertyName("addressNumber")]
        public string AddressNumber { get; set; }

        [JsonPropertyName("phone")]
        public string Phone { get; set; }

        public override string ToString() => "CheckoutHolderInfo(***)";
    }

    /// <summary>Corpo de POST /pay/{code}/checkout.</summary>
    public class PaymentCheckoutRequest
    {
        [JsonPropertyName("method")]
        public string Method { get; set; }

        [JsonPropertyName("creditCard")]
        public CheckoutCardInfo CreditCard { get; set; }

        [JsonPropertyName("holder")]
        public CheckoutHolderInfo Holder { get; set; }

        public override string ToString() => "PaymentCheckoutRequest(***)";
    }

    /// <summary>Corpo de POST /pay/{code}/card (troca do cartão da recorrência).</summary>
    public class ChangeCardRequest
    {
        [JsonPropertyName("creditCard")]
        public CheckoutCardInfo CreditCard { get; set; }

        [JsonPropertyName("holder")]
        public CheckoutHolderInfo Holder { get; set; }

        public override string ToString() => "ChangeCardRequest(***)";
    }

    /// <summary>Resposta do checkout.</summary>
    public class PaymentCheckoutInfo
    {
        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("current")]
        public CurrentPaymentInfo Current { get; set; }
    }

    /// <summary>Erro padrão { code, message } das rotas novas.</summary>
    public class PaymentErrorInfo
    {
        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }

    public class PaymentStatusInfo
    {
        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("current")]
        public PaymentStatusCurrentInfo Current { get; set; }
    }

    public class PaymentStatusCurrentInfo
    {
        [JsonPropertyName("paymentId")]
        public long PaymentId { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("method")]
        public string Method { get; set; }
    }
}
