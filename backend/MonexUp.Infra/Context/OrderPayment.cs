using System;
using System.Collections.Generic;

namespace DB.Infra.Context;

public partial class OrderPayment
{
    public long PaymentId { get; set; }

    public long OrderId { get; set; }

    public string GatewayPaymentId { get; set; }

    public int Method { get; set; }

    public decimal Amount { get; set; }

    public decimal? PaidAmount { get; set; }

    public DateTime DueDate { get; set; }

    public int Status { get; set; }

    public string PixCopyPaste { get; set; }

    public DateTime? PixExpiresAt { get; set; }

    public string BoletoLine { get; set; }

    public string CardBrand { get; set; }

    public string CardLast4 { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? AppliedAt { get; set; }

    public DateTime? ReversedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Order Order { get; set; }
}
