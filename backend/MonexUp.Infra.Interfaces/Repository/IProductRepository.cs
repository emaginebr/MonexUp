using System.Collections.Generic;

namespace Core.Domain.Repository
{
    public interface IProductRepository<TModel, TFactory>
    {
        /// <summary>Busca paginada (20 por página) por rede, palavra-chave (código ou nome), categoria e situação (0 = todas).</summary>
        IEnumerable<TModel> Search(long networkId, string keyword, long? categoryId, int status, int pageNum, out int pageCount, TFactory factory);
        TModel GetById(long id, TFactory factory);
        /// <summary>Código já usado na rede (sem diferenciar maiúsculas), ignorando o produto <paramref name="excludeProductId"/>.</summary>
        bool ExistsCode(long networkId, string code, long excludeProductId);
        bool HasCharges(long productId);
        int CountByCategory(long categoryId);
        /// <summary>Lança ConflictException quando o índice único (rede, código) é violado.</summary>
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
        void Delete(long productId);
    }
}
