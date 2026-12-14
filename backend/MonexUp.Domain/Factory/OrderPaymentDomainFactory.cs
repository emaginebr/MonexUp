using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class OrderPaymentDomainFactory : IOrderPaymentDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IOrderPaymentRepository<IOrderPaymentModel, IOrderPaymentDomainFactory> _repository;

        public OrderPaymentDomainFactory(IUnitOfWork unitOfWork, IOrderPaymentRepository<IOrderPaymentModel, IOrderPaymentDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IOrderPaymentModel BuildOrderPaymentModel()
        {
            return new OrderPaymentModel(_unitOfWork, _repository);
        }
    }
}
