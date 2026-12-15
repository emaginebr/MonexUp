using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class ProductCategoryDomainFactory : IProductCategoryDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductCategoryRepository<IProductCategoryModel, IProductCategoryDomainFactory> _repository;

        public ProductCategoryDomainFactory(IUnitOfWork unitOfWork, IProductCategoryRepository<IProductCategoryModel, IProductCategoryDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IProductCategoryModel BuildProductCategoryModel()
        {
            return new ProductCategoryModel(_unitOfWork, _repository);
        }
    }
}
