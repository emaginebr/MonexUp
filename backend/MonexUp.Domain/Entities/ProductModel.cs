using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Product;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Impl.Models
{
    public class ProductModel : IProductModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductRepository<IProductModel, IProductDomainFactory> _repository;

        public ProductModel(IUnitOfWork unitOfWork, IProductRepository<IProductModel, IProductDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long ProductId { get; set; }
        public long NetworkId { get; set; }
        public long? CategoryId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ProductPriceTypeEnum PriceType { get; set; }
        public decimal? Price { get; set; }
        public decimal DeliveryPrice { get; set; }
        public ProductCommissionTypeEnum? CommissionType { get; set; }
        public decimal? CommissionValue { get; set; }
        public ProductTypeEnum ProductType { get; set; }
        public int Frequency { get; set; }
        public bool IsDonation { get; set; }
        public ProductStatusEnum Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public IEnumerable<IProductModel> Search(long networkId, string keyword, long? categoryId, ProductStatusEnum? status, int pageNum, out int pageCount, IProductDomainFactory factory)
        {
            return _repository.Search(networkId, keyword, categoryId, status.HasValue ? (int)status.Value : 0, pageNum, out pageCount, factory);
        }

        public IProductModel GetById(long id, IProductDomainFactory factory) => _repository.GetById(id, factory);

        public bool ExistsCode(long networkId, string code, long excludeProductId, IProductDomainFactory factory)
            => _repository.ExistsCode(networkId, code, excludeProductId);

        public bool HasCharges(IProductDomainFactory factory) => _repository.HasCharges(ProductId);

        public int CountByCategory(long categoryId, IProductDomainFactory factory) => _repository.CountByCategory(categoryId);

        public IProductModel Insert(IProductDomainFactory factory) => _repository.Insert(this, factory);

        public IProductModel Update(IProductDomainFactory factory) => _repository.Update(this, factory);

        public void Delete(IProductDomainFactory factory) => _repository.Delete(ProductId);
    }
}
