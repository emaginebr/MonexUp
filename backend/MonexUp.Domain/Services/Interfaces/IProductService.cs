using MonexUp.DTO.Product;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    /// <summary>
    /// Cadastro de produtos da rede. Escrita: gestor da rede ou admin; leitura: membro ativo ou admin.
    /// Lança MonexUpException (400/403/404/409).
    /// </summary>
    public interface IProductService
    {
        Task<ProductSearchResult> SearchAsync(long networkId, string keyword, long? categoryId, ProductStatusEnum? status, int pageNum, long userId, CancellationToken cancellationToken = default);
        Task<ProductInfo> GetAsync(long productId, long userId, CancellationToken cancellationToken = default);
        Task<ProductInfo> InsertAsync(ProductInsertInfo info, long userId, CancellationToken cancellationToken = default);
        Task<ProductInfo> UpdateAsync(ProductUpdateInfo info, long userId, CancellationToken cancellationToken = default);
        Task DeleteAsync(long productId, long userId, CancellationToken cancellationToken = default);
        /// <summary>Descrição e foto principal atuais (a falha do armazenamento só gera warning e deixa a foto nula).</summary>
        Task<ProductPresentationInfo> GetPresentationAsync(long productId, CancellationToken cancellationToken = default);
    }
}
