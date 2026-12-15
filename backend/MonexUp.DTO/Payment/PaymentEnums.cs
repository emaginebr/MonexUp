namespace MonexUp.DTO.Payment
{
    /// <summary>Forma de pagamento: 1 PIX, 2 boleto, 3 cartão.</summary>
    public enum PaymentMethodEnum
    {
        Pix = 1,
        Boleto = 2,
        CreditCard = 3
    }

    /// <summary>Situação de uma parcela (monexup_order_payments.status).</summary>
    public enum PaymentStatusEnum
    {
        Pending = 1,
        Paid = 2,
        Overdue = 3,
        Refused = 4,
        Canceled = 5,
        Refunded = 6,
        UnderReview = 7
    }

    /// <summary>Periodicidade da cobrança, em meses (0 = avulsa).</summary>
    public enum ChargeFrequencyEnum
    {
        OneTime = 0,
        Monthly = 1,
        Bimonthly = 2,
        Quarterly = 3,
        Semiannual = 6,
        Annual = 12
    }
}
