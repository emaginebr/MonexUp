using System;

namespace MonexUp.Domain.Exceptions
{
    /// <summary>
    /// Erro do fluxo de cobrança com código estável e mensagem fixa (contracts/api.md). Nunca carrega texto do
    /// provedor, nem dado do pagador: a API responde <c>{ code, message }</c>.
    /// </summary>
    public class PaymentFlowException : MonexUpException
    {
        public const string INVALID_REQUEST = "invalid_request";
        public const string AMOUNT_BELOW_MINIMUM = "amount_below_minimum";
        public const string CARD_REFUSED = "card_refused";
        public const string FORBIDDEN = "forbidden";
        public const string NOT_FOUND = "not_found";
        public const string ALREADY_PAID = "already_paid";
        public const string METHOD_LOCKED = "method_locked";
        public const string TOO_MANY_REQUESTS = "too_many_requests";
        public const string PROVIDER_ERROR = "payment_provider_error";
        public const string UNAVAILABLE = "payments_unavailable";

        public string Code { get; }

        public PaymentFlowException(int statusCode, string code, string message, Exception inner = null)
            : base(statusCode, message)
        {
            Code = code;
            if (inner != null)
                Data["inner"] = inner.GetType().Name;
        }

        public static PaymentFlowException InvalidRequest() =>
            new PaymentFlowException(400, INVALID_REQUEST, "Dados inválidos. Confira os campos.");

        public static PaymentFlowException AmountBelowMinimum() =>
            new PaymentFlowException(400, AMOUNT_BELOW_MINIMUM, "O valor mínimo da cobrança é R$ 5,00.");

        public static PaymentFlowException CardRefused() =>
            new PaymentFlowException(402, CARD_REFUSED, "Pagamento não aprovado. Confira os dados ou use outro cartão.");

        public static PaymentFlowException Forbidden() =>
            new PaymentFlowException(403, FORBIDDEN, "Você não tem permissão para esta ação.");

        public static PaymentFlowException NotFound() =>
            new PaymentFlowException(404, NOT_FOUND, "Cobrança não encontrada.");

        public static PaymentFlowException AlreadyPaid() =>
            new PaymentFlowException(409, ALREADY_PAID, "Esta cobrança já foi paga.");

        public static PaymentFlowException MethodLocked() =>
            new PaymentFlowException(409, METHOD_LOCKED, "Esta cobrança recorrente já tem uma forma de pagamento definida.");

        public static PaymentFlowException TooManyRequests() =>
            new PaymentFlowException(429, TOO_MANY_REQUESTS, "Muitas tentativas. Aguarde alguns minutos.");

        public static PaymentFlowException ProviderError(Exception inner = null) =>
            new PaymentFlowException(502, PROVIDER_ERROR, "Não foi possível processar o pagamento agora. Tente novamente.", inner);

        public static PaymentFlowException Unavailable() =>
            new PaymentFlowException(503, UNAVAILABLE, "Pagamentos indisponíveis no momento.");
    }
}
