using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class ProductDomainFactory : IProductDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductRepository<IProductModel, IProductDomainFactory> _repository;

        public ProductDomainFactory(IUnitOfWork unitOfWork, IProductRepository<IProductModel, IProductDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IProductModel BuildProductModel()
        {
            return new ProductModel(_unitOfWork, _repository);
        }
    }
}
