using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.Asaas
{
    // Camada de integração com o provedor de pagamento (skill dotnet-asaas).
    // O nome do provedor só pode aparecer aqui, em Infra e nas Settings.

    public static class AsaasBillingType
    {
        public const string PIX = "PIX";
        public const string BOLETO = "BOLETO";
        public const string CREDIT_CARD = "CREDIT_CARD";
        public const string UNDEFINED = "UNDEFINED";
    }

    public static class AsaasCycle
    {
        public const string MONTHLY = "MONTHLY";
        public const string BIMONTHLY = "BIMONTHLY";
        public const string QUARTERLY = "QUARTERLY";
        public const string SEMIANNUALLY = "SEMIANNUALLY";
        public const string YEARLY = "YEARLY";
    }

    public static class AsaasPaymentStatus
    {
        public const string PENDING = "PENDING";
        public const string AWAITING_RISK_ANALYSIS = "AWAITING_RISK_ANALYSIS";
        public const string CONFIRMED = "CONFIRMED";
        public const string RECEIVED = "RECEIVED";
        public const string RECEIVED_IN_CASH = "RECEIVED_IN_CASH";
        public const string OVERDUE = "OVERDUE";
        public const string REFUND_REQUESTED = "REFUND_REQUESTED";
        public const string REFUND_IN_PROGRESS = "REFUND_IN_PROGRESS";
        public const string REFUNDED = "REFUNDED";
        public const string CHARGEBACK_REQUESTED = "CHARGEBACK_REQUESTED";
        public const string CHARGEBACK_DISPUTE = "CHARGEBACK_DISPUTE";
        public const string AWAITING_CHARGEBACK_REVERSAL = "AWAITING_CHARGEBACK_REVERSAL";

        /// <summary>Pago para fins do produto (cartão confirmado ou dinheiro recebido).</summary>
        public static bool IsPaid(string status) =>
            status == CONFIRMED || status == RECEIVED || status == RECEIVED_IN_CASH;

        /// <summary>Estornado ou em chargeback.</summary>
        public static bool IsReversed(string status) =>
            status == REFUNDED || status == REFUND_REQUESTED || status == REFUND_IN_PROGRESS
            || status == CHARGEBACK_REQUESTED || status == CHARGEBACK_DISPUTE || status == AWAITING_CHARGEBACK_REVERSAL;
    }

    public class AsaasCustomerRequest
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Só dígitos.</summary>
        [JsonPropertyName("cpfCnpj")]
        public string CpfCnpj { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; }

        [JsonPropertyName("mobilePhone")]
        public string MobilePhone { get; set; }

        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        /// <summary>true = o provedor não envia email/SMS de cobrança ao pagador.</summary>
        [JsonPropertyName("notificationDisabled")]
        public bool? NotificationDisabled { get; set; }

        public override string ToString() => "AsaasCustomerRequest(***)";
    }

    public class AsaasCustomerInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        [JsonPropertyName("deleted")]
        public bool Deleted { get; set; }
    }

    public class AsaasListResponse<T>
    {
        [JsonPropertyName("hasMore")]
        public bool HasMore { get; set; }

        [JsonPropertyName("totalCount")]
        public int TotalCount { get; set; }

        [JsonPropertyName("data")]
        public List<T> Data { get; set; } = new List<T>();
    }

    public class AsaasCreditCardInfo
    {
        [JsonPropertyName("holderName")]
        public string HolderName { get; set; } = string.Empty;

        [JsonPropertyName("number")]
        public string Number { get; set; } = string.Empty;

        [JsonPropertyName("expiryMonth")]
        public string ExpiryMonth { get; set; } = string.Empty;

        /// <summary>4 dígitos.</summary>
        [JsonPropertyName("expiryYear")]
        public string ExpiryYear { get; set; } = string.Empty;

        [JsonPropertyName("ccv")]
        public string Ccv { get; set; } = string.Empty;

        public override string ToString() => "AsaasCreditCardInfo(***)";
    }

    public class AsaasCreditCardHolderInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("cpfCnpj")]
        public string CpfCnpj { get; set; } = string.Empty;

        [JsonPropertyName("postalCode")]
        public string PostalCode { get; set; } = string.Empty;

        [JsonPropertyName("addressNumber")]
        public string AddressNumber { get; set; } = string.Empty;

        [JsonPropertyName("addressComplement")]
        public string AddressComplement { get; set; }

        [JsonPropertyName("phone")]
        public string Phone { get; set; }

        [JsonPropertyName("mobilePhone")]
        public string MobilePhone { get; set; }

        public override string ToString() => "AsaasCreditCardHolderInfo(***)";
    }

    public class AsaasPaymentRequest
    {
        [JsonPropertyName("customer")]
        public string Customer { get; set; } = string.Empty;

        [JsonPropertyName("billingType")]
        public string BillingType { get; set; } = AsaasBillingType.PIX;

        [JsonPropertyName("value")]
        public decimal Value { get; set; }

        /// <summary>yyyy-MM-dd.</summary>
        [JsonPropertyName("dueDate")]
        public string DueDate { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; }

        /// <summary>Id da cobrança no MonexUp: é como o aviso volta para a parcela.</summary>
        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        [JsonPropertyName("creditCard")]
        public AsaasCreditCardInfo CreditCard { get; set; }

        [JsonPropertyName("creditCardHolderInfo")]
        public AsaasCreditCardHolderInfo CreditCardHolderInfo { get; set; }

        [JsonPropertyName("creditCardToken")]
        public string CreditCardToken { get; set; }

        /// <summary>IP do comprador: obrigatório no cartão.</summary>
        [JsonPropertyName("remoteIp")]
        public string RemoteIp { get; set; }

        public override string ToString() => "AsaasPaymentRequest(***)";
    }

    public class AsaasCreditCardResult
    {
        /// <summary>Últimos 4 dígitos.</summary>
        [JsonPropertyName("creditCardNumber")]
        public string CreditCardNumber { get; set; }

        [JsonPropertyName("creditCardBrand")]
        public string CreditCardBrand { get; set; }

        [JsonPropertyName("creditCardToken")]
        public string CreditCardToken { get; set; }

        public override string ToString() => "AsaasCreditCardResult(***)";
    }

    public class AsaasPaymentInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("customer")]
        public string Customer { get; set; }

        [JsonPropertyName("subscription")]
        public string Subscription { get; set; }

        [JsonPropertyName("billingType")]
        public string BillingType { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("value")]
        public decimal Value { get; set; }

        [JsonPropertyName("netValue")]
        public decimal? NetValue { get; set; }

        [JsonPropertyName("dueDate")]
        public string DueDate { get; set; }

        [JsonPropertyName("paymentDate")]
        public string PaymentDate { get; set; }

        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        [JsonPropertyName("bankSlipUrl")]
        public string BankSlipUrl { get; set; }

        [JsonPropertyName("creditCard")]
        public AsaasCreditCardResult CreditCard { get; set; }

        [JsonPropertyName("deleted")]
        public bool Deleted { get; set; }

        public override string ToString() => $"AsaasPaymentInfo({Id}, {Status})";
    }

    public class AsaasTokenizeCardRequest
    {
        [JsonPropertyName("customer")]
        public string Customer { get; set; } = string.Empty;

        [JsonPropertyName("creditCard")]
        public AsaasCreditCardInfo CreditCard { get; set; } = new AsaasCreditCardInfo();

        [JsonPropertyName("creditCardHolderInfo")]
        public AsaasCreditCardHolderInfo CreditCardHolderInfo { get; set; } = new AsaasCreditCardHolderInfo();

        [JsonPropertyName("remoteIp")]
        public string RemoteIp { get; set; } = string.Empty;

        public override string ToString() => "AsaasTokenizeCardRequest(***)";
    }

    public class AsaasPixQrCodeInfo
    {
        /// <summary>PNG em Base64.</summary>
        [JsonPropertyName("encodedImage")]
        public string EncodedImage { get; set; }

        /// <summary>PIX copia e cola.</summary>
        [JsonPropertyName("payload")]
        public string Payload { get; set; }

        [JsonPropertyName("expirationDate")]
        public string ExpirationDate { get; set; }
    }

    public class AsaasBoletoInfo
    {
        /// <summary>Linha digitável.</summary>
        [JsonPropertyName("identificationField")]
        public string IdentificationField { get; set; }

        [JsonPropertyName("nossoNumero")]
        public string NossoNumero { get; set; }

        [JsonPropertyName("barCode")]
        public string BarCode { get; set; }
    }

    public class AsaasRefundRequest
    {
        /// <summary>Nulo = estorno total.</summary>
        [JsonPropertyName("value")]
        public decimal? Value { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }
    }

    public class AsaasSubscriptionRequest
    {
        [JsonPropertyName("customer")]
        public string Customer { get; set; } = string.Empty;

        [JsonPropertyName("billingType")]
        public string BillingType { get; set; } = AsaasBillingType.PIX;

        [JsonPropertyName("value")]
        public decimal Value { get; set; }

        /// <summary>yyyy-MM-dd da primeira cobrança.</summary>
        [JsonPropertyName("nextDueDate")]
        public string NextDueDate { get; set; } = string.Empty;

        /// <summary>Ver <see cref="AsaasCycle"/>.</summary>
        [JsonPropertyName("cycle")]
        public string Cycle { get; set; } = AsaasCycle.MONTHLY;

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        [JsonPropertyName("creditCard")]
        public AsaasCreditCardInfo CreditCard { get; set; }

        [JsonPropertyName("creditCardHolderInfo")]
        public AsaasCreditCardHolderInfo CreditCardHolderInfo { get; set; }

        [JsonPropertyName("creditCardToken")]
        public string CreditCardToken { get; set; }

        [JsonPropertyName("remoteIp")]
        public string RemoteIp { get; set; }

        public override string ToString() => "AsaasSubscriptionRequest(***)";
    }

    public class AsaasSubscriptionCreditCardRequest
    {
        [JsonPropertyName("creditCard")]
        public AsaasCreditCardInfo CreditCard { get; set; } = new AsaasCreditCardInfo();

        [JsonPropertyName("creditCardHolderInfo")]
        public AsaasCreditCardHolderInfo CreditCardHolderInfo { get; set; } = new AsaasCreditCardHolderInfo();

        [JsonPropertyName("remoteIp")]
        public string RemoteIp { get; set; } = string.Empty;

        public override string ToString() => "AsaasSubscriptionCreditCardRequest(***)";
    }

    public class AsaasSubscriptionInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("nextDueDate")]
        public string NextDueDate { get; set; }

        [JsonPropertyName("externalReference")]
        public string ExternalReference { get; set; }

        [JsonPropertyName("creditCard")]
        public AsaasCreditCardResult CreditCard { get; set; }
    }

    public class AsaasWebhookEvent
    {
        /// <summary>evt_...: chave de idempotência.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("event")]
        public string Event { get; set; } = string.Empty;

        [JsonPropertyName("dateCreated")]
        public string DateCreated { get; set; }

        [JsonPropertyName("payment")]
        public AsaasPaymentInfo Payment { get; set; }

        /// <summary>O corpo traz nome, CPF e email do pagador: nunca logar.</summary>
        public override string ToString() => $"AsaasWebhookEvent({Id}, {Event})";
    }

    public class AsaasErrorItem
    {
        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }
    }

    public class AsaasErrorResponse
    {
        [JsonPropertyName("errors")]
        public List<AsaasErrorItem> Errors { get; set; }
    }

    /// <summary>Arquivo baixado do provedor (PDF do boleto), servido pela própria API.</summary>
    public class AsaasFileResult
    {
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = "application/pdf";
    }

    public class AsaasException : Exception
    {
        public HttpStatusCode? StatusCode { get; }

        /// <summary>Códigos do provedor (ex.: invalid_creditCard). Nunca a descrição crua no log.</summary>
        public IReadOnlyList<string> ErrorCodes { get; }

        public AsaasException(string message, HttpStatusCode? statusCode = null,
            IReadOnlyList<string> errorCodes = null, Exception inner = null)
            : base(message, inner)
        {
            StatusCode = statusCode;
            ErrorCodes = errorCodes ?? Array.Empty<string>();
        }

        /// <summary>Rede, timeout, 429 e 5xx: vale tentar de novo (em segundo plano).</summary>
        public bool IsTransient => StatusCode == null || (int)StatusCode == 429 || (int)StatusCode >= 500;

        /// <summary>401/403: chave errada, de outro ambiente ou sem permissão.</summary>
        public bool IsMisconfigured => StatusCode == HttpStatusCode.Unauthorized || StatusCode == HttpStatusCode.Forbidden;
    }
}
