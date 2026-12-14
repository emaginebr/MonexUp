using System;

namespace DB.Infra.Context;

public partial class PaymentCustomer
{
    public long CustomerId { get; set; }

    public string Document { get; set; }

    public string GatewayCustomerId { get; set; }

    public string Name { get; set; }

    public string Email { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
