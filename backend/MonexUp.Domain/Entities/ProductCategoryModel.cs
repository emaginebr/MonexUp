using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Impl.Models
{
    public class ProductCategoryModel : IProductCategoryModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductCategoryRepository<IProductCategoryModel, IProductCategoryDomainFactory> _repository;

        public ProductCategoryModel(IUnitOfWork unitOfWork, IProductCategoryRepository<IProductCategoryModel, IProductCategoryDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long CategoryId { get; set; }
        public long NetworkId { get; set; }
        public string Name { get; set; }
        public DateTime CreatedAt { get; set; }

        public IEnumerable<IProductCategoryModel> ListByNetwork(long networkId, IProductCategoryDomainFactory factory)
            => _repository.ListByNetwork(networkId, factory);

        public IProductCategoryModel GetById(long id, IProductCategoryDomainFactory factory) => _repository.GetById(id, factory);

        public bool ExistsName(long networkId, string name, long excludeCategoryId, IProductCategoryDomainFactory factory)
            => _repository.ExistsName(networkId, name, excludeCategoryId);

        public IProductCategoryModel Insert(IProductCategoryDomainFactory factory) => _repository.Insert(this, factory);

        public IProductCategoryModel Update(IProductCategoryDomainFactory factory) => _repository.Update(this, factory);

        public void Delete(IProductCategoryDomainFactory factory) => _repository.Delete(CategoryId);
    }
}
