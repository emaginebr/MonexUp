using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;

namespace MonexUp.Domain.Impl.Models
{
    public class PaymentCustomerModel : IPaymentCustomerModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPaymentCustomerRepository<IPaymentCustomerModel, IPaymentCustomerDomainFactory> _repository;

        public PaymentCustomerModel(IUnitOfWork unitOfWork, IPaymentCustomerRepository<IPaymentCustomerModel, IPaymentCustomerDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long CustomerId { get; set; }
        public string Document { get; set; }
        public string GatewayCustomerId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public IPaymentCustomerModel GetByDocument(string document, IPaymentCustomerDomainFactory factory)
            => _repository.GetByDocument(document, factory);

        public IPaymentCustomerModel Insert(IPaymentCustomerDomainFactory factory) => _repository.Insert(this, factory);

        public IPaymentCustomerModel Update(IPaymentCustomerDomainFactory factory) => _repository.Update(this, factory);
    }
}
