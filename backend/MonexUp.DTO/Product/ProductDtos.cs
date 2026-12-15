using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.Product
{
    public class ProductImageInfo
    {
        [JsonPropertyName("imageId")]
        public long ImageId { get; set; }

        [JsonPropertyName("url")]
        public string Url { get; set; }

        [JsonPropertyName("isMain")]
        public bool IsMain { get; set; }

        [JsonPropertyName("sortOrder")]
        public int SortOrder { get; set; }
    }

    public class ProductInfo
    {
        [JsonPropertyName("productId")]
        public long ProductId { get; set; }

        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("categoryId")]
        public long? CategoryId { get; set; }

        [JsonPropertyName("categoryName")]
        public string CategoryName { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("priceType")]
        public ProductPriceTypeEnum PriceType { get; set; }

        [JsonPropertyName("price")]
        public decimal? Price { get; set; }

        [JsonPropertyName("deliveryPrice")]
        public decimal DeliveryPrice { get; set; }

        [JsonPropertyName("commissionType")]
        public ProductCommissionTypeEnum? CommissionType { get; set; }

        [JsonPropertyName("commissionValue")]
        public decimal? CommissionValue { get; set; }

        [JsonPropertyName("productType")]
        public ProductTypeEnum ProductType { get; set; }

        /// <summary>Meses entre cobranças: 0 (compra), 1, 2, 3, 6 ou 12.</summary>
        [JsonPropertyName("frequency")]
        public int Frequency { get; set; }

        [JsonPropertyName("isDonation")]
        public bool IsDonation { get; set; }

        [JsonPropertyName("status")]
        public ProductStatusEnum Status { get; set; }

        [JsonPropertyName("mainImageUrl")]
        public string MainImageUrl { get; set; }

        [JsonPropertyName("images")]
        public IList<ProductImageInfo> Images { get; set; } = new List<ProductImageInfo>();

        [JsonPropertyName("hasCharges")]
        public bool HasCharges { get; set; }
    }

    /// <summary>Corpo de POST /Product/insert.</summary>
    public class ProductInsertInfo
    {
        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("categoryId")]
        public long? CategoryId { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("priceType")]
        public ProductPriceTypeEnum PriceType { get; set; } = ProductPriceTypeEnum.Fixed;

        [JsonPropertyName("price")]
        public decimal? Price { get; set; }

        [JsonPropertyName("deliveryPrice")]
        public decimal DeliveryPrice { get; set; }

        [JsonPropertyName("commissionType")]
        public ProductCommissionTypeEnum? CommissionType { get; set; }

        [JsonPropertyName("commissionValue")]
        public decimal? CommissionValue { get; set; }

        [JsonPropertyName("productType")]
        public ProductTypeEnum ProductType { get; set; } = ProductTypeEnum.Purchase;

        [JsonPropertyName("frequency")]
        public int Frequency { get; set; }

        [JsonPropertyName("isDonation")]
        public bool IsDonation { get; set; }

        [JsonPropertyName("status")]
        public ProductStatusEnum Status { get; set; } = ProductStatusEnum.Active;
    }

    /// <summary>Corpo de PUT /Product/update (mesmos campos do insert mais o productId; networkId vem do produto).</summary>
    public class ProductUpdateInfo : ProductInsertInfo
    {
        [JsonPropertyName("productId")]
        public long ProductId { get; set; }
    }

    public class ProductSearchResult
    {
        [JsonPropertyName("items")]
        public IList<ProductInfo> Items { get; set; } = new List<ProductInfo>();

        [JsonPropertyName("pageNum")]
        public int PageNum { get; set; }

        [JsonPropertyName("pageCount")]
        public int PageCount { get; set; }
    }

    public class ProductCategoryInfo
    {
        [JsonPropertyName("categoryId")]
        public long CategoryId { get; set; }

        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("productCount")]
        public int ProductCount { get; set; }
    }

    public class ProductCategoryInsertInfo
    {
        [JsonPropertyName("networkId")]
        public long NetworkId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class ProductCategoryUpdateInfo
    {
        [JsonPropertyName("categoryId")]
        public long CategoryId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }
}
