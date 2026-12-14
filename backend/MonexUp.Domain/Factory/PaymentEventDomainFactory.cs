using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class PaymentEventDomainFactory : IPaymentEventDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPaymentEventRepository<IPaymentEventModel, IPaymentEventDomainFactory> _repository;

        public PaymentEventDomainFactory(IUnitOfWork unitOfWork, IPaymentEventRepository<IPaymentEventModel, IPaymentEventDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IPaymentEventModel BuildPaymentEventModel()
        {
            return new PaymentEventModel(_unitOfWork, _repository);
        }
    }
}
