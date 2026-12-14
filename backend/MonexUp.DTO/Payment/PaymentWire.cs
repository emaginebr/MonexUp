using MonexUp.DTO.Order;

namespace MonexUp.DTO.Payment
{
    /// <summary>Texto público (contracts/api.md) de métodos e situações.</summary>
    public static class PaymentWire
    {
        public const string METHOD_PIX = "pix";
        public const string METHOD_BOLETO = "boleto";
        public const string METHOD_CREDIT_CARD = "credit_card";

        public static string ToWire(this PaymentMethodEnum method) => method switch
        {
            PaymentMethodEnum.Pix => METHOD_PIX,
            PaymentMethodEnum.Boleto => METHOD_BOLETO,
            _ => METHOD_CREDIT_CARD
        };

        public static bool TryParseMethod(string value, out PaymentMethodEnum method)
        {
            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case METHOD_PIX: method = PaymentMethodEnum.Pix; return true;
                case METHOD_BOLETO: method = PaymentMethodEnum.Boleto; return true;
                case METHOD_CREDIT_CARD: method = PaymentMethodEnum.CreditCard; return true;
                default: method = default; return false;
            }
        }

        public static string ToWire(this PaymentStatusEnum status) => status switch
        {
            PaymentStatusEnum.Pending => "pending",
            PaymentStatusEnum.Paid => "paid",
            PaymentStatusEnum.Overdue => "overdue",
            PaymentStatusEnum.Refused => "refused",
            PaymentStatusEnum.Canceled => "canceled",
            PaymentStatusEnum.Refunded => "refunded",
            _ => "under_review"
        };

        public static string ToWire(this OrderStatusEnum status) => status switch
        {
            OrderStatusEnum.Pending => "pending",
            OrderStatusEnum.Paid => "paid",
            OrderStatusEnum.Active => "active",
            OrderStatusEnum.Overdue => "overdue",
            OrderStatusEnum.UnderReview => "under_review",
            OrderStatusEnum.Refunded => "refunded",
            _ => "canceled"
        };
    }
}
