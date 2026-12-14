using System;
using System.Collections.Generic;

namespace DB.Infra.Context;

public partial class InvoiceFee
{
    public long FeeId { get; set; }

    public long? NetworkId { get; set; }

    public long? UserId { get; set; }

    public double Amount { get; set; }

    public DateTime? PaidAt { get; set; }

    public long? PaymentId { get; set; }

    public DateTime? ReversedAt { get; set; }

    public long? PaidAmountCentsAtRecord { get; set; }

    public int? Role { get; set; }

    public DateTime? WithdrawalDueDate { get; set; }

    public virtual Network Network { get; set; }

    public virtual OrderPayment Payment { get; set; }
}
