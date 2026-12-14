using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class PaymentCustomerDomainFactory : IPaymentCustomerDomainFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPaymentCustomerRepository<IPaymentCustomerModel, IPaymentCustomerDomainFactory> _repository;

        public PaymentCustomerDomainFactory(IUnitOfWork unitOfWork, IPaymentCustomerRepository<IPaymentCustomerModel, IPaymentCustomerDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public IPaymentCustomerModel BuildPaymentCustomerModel()
        {
            return new PaymentCustomerModel(_unitOfWork, _repository);
        }
    }
}
