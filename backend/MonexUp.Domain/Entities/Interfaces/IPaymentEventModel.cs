using MonexUp.Domain.Interfaces.Factory;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Aviso do provedor já recebido (idempotência). O corpo não é guardado.</summary>
    public interface IPaymentEventModel
    {
        long EventId { get; set; }
        string GatewayEventId { get; set; }
        string EventType { get; set; }
        string GatewayPaymentId { get; set; }
        DateTime ReceivedAt { get; set; }
        DateTime? ProcessedAt { get; set; }
        string Error { get; set; }

        /// <summary>Grava o evento. Devolve false se o id já existia (aviso repetido).</summary>
        bool TryInsert(IPaymentEventDomainFactory factory);
        IPaymentEventModel GetByGatewayEventId(string gatewayEventId, IPaymentEventDomainFactory factory);
        void MarkProcessed(string error, IPaymentEventDomainFactory factory);
        IList<IPaymentEventModel> ListUnprocessed(DateTime receivedBefore, int max, IPaymentEventDomainFactory factory);
    }
}
