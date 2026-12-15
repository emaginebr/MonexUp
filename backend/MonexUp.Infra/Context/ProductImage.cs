using System;

namespace DB.Infra.Context;

public partial class ProductImage
{
    public long ImageId { get; set; }

    public long ProductId { get; set; }

    public string ImageKey { get; set; }

    public int SortOrder { get; set; }

    public bool IsMain { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Product Product { get; set; }
}
