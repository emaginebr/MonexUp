using System;
using System.Collections.Generic;

namespace DB.Infra.Context;

public partial class ProductCategory
{
    public long CategoryId { get; set; }

    public long NetworkId { get; set; }

    public string Name { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Network Network { get; set; }

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
