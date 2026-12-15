using System;
using System.Collections.Generic;

namespace DB.Infra.Context;

public partial class Order
{
    public long OrderId { get; set; }

    public long NetworkId { get; set; }

    public long? SellerId { get; set; }

    public long? UserId { get; set; }

    public string CustomerName { get; set; }

    public string CustomerEmail { get; set; }

    public string CustomerDocument { get; set; }

    public string CustomerPhone { get; set; }

    public string Description { get; set; }

    public decimal Amount { get; set; }

    public int Frequency { get; set; }

    public DateTime StartDate { get; set; }

    public string PublicCode { get; set; }

    public int Status { get; set; }

    public int? PaymentMethod { get; set; }

    public string GatewayCustomerId { get; set; }

    public string GatewaySubscriptionId { get; set; }

    public string CardBrand { get; set; }

    public string CardLast4 { get; set; }

    public DateTime? CanceledAt { get; set; }

    public long? ProductId { get; set; }

    public string ProductCode { get; set; }

    public string ProductName { get; set; }

    public decimal DeliveryAmount { get; set; }

    public int? CommissionType { get; set; }

    public decimal? CommissionValue { get; set; }

    public bool IsDonation { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Network Network { get; set; }

    public virtual Product Product { get; set; }

    public virtual ICollection<OrderPayment> Payments { get; set; } = new List<OrderPayment>();
}
