using System;
using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IOrderPaymentRepository<TModel, TFactory>
    {
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
        TModel GetById(long paymentId, TFactory factory);
        TModel GetByGatewayPaymentId(string gatewayPaymentId, TFactory factory);
        IEnumerable<TModel> ListByOrder(long orderId, TFactory factory);
        IEnumerable<TModel> ListUnresolved(DateTime olderThan, int max, TFactory factory);
        IEnumerable<TModel> Search(long networkId, long? userId, long? sellerId, int? status, string keyword,
            DateTime? fromDate, DateTime? toDate, int pageNum, int pageSize, out int totalCount, TFactory factory);
        bool TryMarkApplied(long paymentId, DateTime appliedAt);
    }
}
