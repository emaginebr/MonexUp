using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MonexUp.Domain.Impl.Models
{
    public class ProductImageModel : IProductImageModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductImageRepository<IProductImageModel, IProductImageDomainFactory> _repository;

        public ProductImageModel(IUnitOfWork unitOfWork, IProductImageRepository<IProductImageModel, IProductImageDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long ImageId { get; set; }
        public long ProductId { get; set; }
        public string ImageKey { get; set; }
        public int SortOrder { get; set; }
        public bool IsMain { get; set; }
        public DateTime CreatedAt { get; set; }

        public IList<IProductImageModel> ListByProduct(long productId, IProductImageDomainFactory factory)
            => _repository.ListByProduct(productId, factory).ToList();

        public IProductImageModel GetById(long id, IProductImageDomainFactory factory) => _repository.GetById(id, factory);

        public int CountByProduct(long productId, IProductImageDomainFactory factory) => _repository.CountByProduct(productId);

        public IProductImageModel Insert(IProductImageDomainFactory factory) => _repository.Insert(this, factory);

        public IProductImageModel Update(IProductImageDomainFactory factory) => _repository.Update(this, factory);

        public void Delete(IProductImageDomainFactory factory) => _repository.Delete(ImageId);
    }
}
