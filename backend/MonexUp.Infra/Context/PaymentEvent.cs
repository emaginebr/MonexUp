using System;

namespace DB.Infra.Context;

public partial class PaymentEvent
{
    public long EventId { get; set; }

    public string GatewayEventId { get; set; }

    public string EventType { get; set; }

    public string GatewayPaymentId { get; set; }

    public DateTime ReceivedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public string Error { get; set; }
}
