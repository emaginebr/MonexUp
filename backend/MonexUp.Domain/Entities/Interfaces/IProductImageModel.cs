using MonexUp.Domain.Interfaces.Factory;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Foto do produto (monexup_product_images). A chave é relativa à pasta do projeto no S3.</summary>
    public interface IProductImageModel
    {
        long ImageId { get; set; }
        long ProductId { get; set; }
        string ImageKey { get; set; }
        int SortOrder { get; set; }
        bool IsMain { get; set; }
        DateTime CreatedAt { get; set; }

        IList<IProductImageModel> ListByProduct(long productId, IProductImageDomainFactory factory);
        IProductImageModel GetById(long id, IProductImageDomainFactory factory);
        int CountByProduct(long productId, IProductImageDomainFactory factory);
        IProductImageModel Insert(IProductImageDomainFactory factory);
        IProductImageModel Update(IProductImageDomainFactory factory);
        void Delete(IProductImageDomainFactory factory);
    }
}
