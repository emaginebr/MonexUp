using MonexUp.DTO.Product;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IProductCategoryService
    {
        Task<IList<ProductCategoryInfo>> ListAsync(long networkId, long userId);
        Task<ProductCategoryInfo> InsertAsync(ProductCategoryInsertInfo info, long userId);
        Task<ProductCategoryInfo> UpdateAsync(ProductCategoryUpdateInfo info, long userId);
        Task DeleteAsync(long categoryId, long userId);
    }
}
