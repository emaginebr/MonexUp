using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IOrderRepository<TModel, TFactory>
    {
        IEnumerable<TModel> Search(long networkId, long? userId, long? sellerId, int pageNum, out int pageCount, TFactory factory);
        IEnumerable<TModel> List(long networkId, long? userId, int status, TFactory factory);
        TModel GetById(long id, TFactory factory);
        TModel GetByPublicCode(string publicCode, TFactory factory);
        TModel GetByGatewaySubscriptionId(string gatewaySubscriptionId, TFactory factory);
        /// <summary>Cobranças recorrentes vivas (com assinatura, não canceladas), por id crescente, a partir de <paramref name="afterOrderId"/>.</summary>
        IEnumerable<TModel> ListWithSubscription(long afterOrderId, int max, TFactory factory);
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
    }
}
