using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IProductCategoryRepository<TModel, TFactory>
    {
        IEnumerable<TModel> ListByNetwork(long networkId, TFactory factory);
        TModel GetById(long id, TFactory factory);
        /// <summary>Nome já usado na rede (sem diferenciar maiúsculas), ignorando a categoria <paramref name="excludeCategoryId"/>.</summary>
        bool ExistsName(long networkId, string name, long excludeCategoryId);
        /// <summary>Lança ConflictException quando o índice único (rede, nome) é violado.</summary>
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
        void Delete(long categoryId);
    }
}
