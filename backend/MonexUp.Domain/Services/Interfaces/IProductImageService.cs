using MonexUp.DTO.Product;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IProductImageService
    {
        /// <summary>Valida e grava a foto (até 10 por produto). A primeira vira a principal. Lança MonexUpException (400/403/404/503).</summary>
        Task<ProductImageInfo> UploadAsync(long productId, long userId, Stream content, string fileName,
            string contentType, long length, CancellationToken cancellationToken = default);
        /// <summary>Remove a foto; se era a principal, promove a de menor ordem.</summary>
        Task DeleteAsync(long productId, long imageId, long userId, CancellationToken cancellationToken = default);
        Task SetMainAsync(long productId, long imageId, long userId, CancellationToken cancellationToken = default);
    }
}
