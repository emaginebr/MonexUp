using MonexUp.Domain.Interfaces.Factory;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Categoria de produtos da rede (monexup_product_categories).</summary>
    public interface IProductCategoryModel
    {
        long CategoryId { get; set; }
        long NetworkId { get; set; }
        string Name { get; set; }
        DateTime CreatedAt { get; set; }

        IEnumerable<IProductCategoryModel> ListByNetwork(long networkId, IProductCategoryDomainFactory factory);
        IProductCategoryModel GetById(long id, IProductCategoryDomainFactory factory);
        bool ExistsName(long networkId, string name, long excludeCategoryId, IProductCategoryDomainFactory factory);
        IProductCategoryModel Insert(IProductCategoryDomainFactory factory);
        IProductCategoryModel Update(IProductCategoryDomainFactory factory);
        void Delete(IProductCategoryDomainFactory factory);
    }
}
