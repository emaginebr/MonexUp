using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IProductImageRepository<TModel, TFactory>
    {
        IEnumerable<TModel> ListByProduct(long productId, TFactory factory);
        TModel GetById(long id, TFactory factory);
        int CountByProduct(long productId);
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
        void Delete(long imageId);
    }
}
