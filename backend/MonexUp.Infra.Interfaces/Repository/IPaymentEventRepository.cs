using System;
using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IPaymentEventRepository<TModel, TFactory>
    {
        bool TryInsert(TModel model, TFactory factory);
        TModel GetByGatewayEventId(string gatewayEventId, TFactory factory);
        void MarkProcessed(long eventId, string error);
        IEnumerable<TModel> ListUnprocessed(DateTime receivedBefore, int max, TFactory factory);
    }
}
