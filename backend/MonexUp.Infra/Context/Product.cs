using System;
using System.Collections.Generic;

namespace DB.Infra.Context;

public partial class Product
{
    public long ProductId { get; set; }

    public long NetworkId { get; set; }

    public long? CategoryId { get; set; }

    public string Code { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public int PriceType { get; set; }

    public decimal? Price { get; set; }

    public decimal DeliveryPrice { get; set; }

    public int? CommissionType { get; set; }

    public decimal? CommissionValue { get; set; }

    public int ProductType { get; set; }

    public int Frequency { get; set; }

    public bool IsDonation { get; set; }

    public int Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Network Network { get; set; }

    public virtual ProductCategory Category { get; set; }

    public virtual ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
