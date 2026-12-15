using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class ProductImageDomainFactory : IProductImageDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProductImageRepository<IProductImageModel, IProductImageDomainFactory> _repository;

        public ProductImageDomainFactory(IUnitOfWork unitOfWork, IProductImageRepository<IProductImageModel, IProductImageDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IProductImageModel BuildProductImageModel()
        {
            return new ProductImageModel(_unitOfWork, _repository);
        }
    }
}
