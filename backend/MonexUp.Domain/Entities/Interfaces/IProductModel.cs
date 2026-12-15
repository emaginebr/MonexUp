using MonexUp.Domain.Interfaces.Factory;
using MonexUp.DTO.Product;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Produto da rede (monexup_products).</summary>
    public interface IProductModel
    {
        long ProductId { get; set; }
        long NetworkId { get; set; }
        long? CategoryId { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        ProductPriceTypeEnum PriceType { get; set; }
        decimal? Price { get; set; }
        decimal DeliveryPrice { get; set; }
        ProductCommissionTypeEnum? CommissionType { get; set; }
        decimal? CommissionValue { get; set; }
        ProductTypeEnum ProductType { get; set; }
        int Frequency { get; set; }
        bool IsDonation { get; set; }
        ProductStatusEnum Status { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        IEnumerable<IProductModel> Search(long networkId, string keyword, long? categoryId, ProductStatusEnum? status, int pageNum, out int pageCount, IProductDomainFactory factory);
        IProductModel GetById(long id, IProductDomainFactory factory);
        bool ExistsCode(long networkId, string code, long excludeProductId, IProductDomainFactory factory);
        bool HasCharges(IProductDomainFactory factory);
        int CountByCategory(long categoryId, IProductDomainFactory factory);
        IProductModel Insert(IProductDomainFactory factory);
        IProductModel Update(IProductDomainFactory factory);
        void Delete(IProductDomainFactory factory);
    }
}
