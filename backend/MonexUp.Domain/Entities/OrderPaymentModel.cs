using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Payment;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MonexUp.Domain.Impl.Models
{
    public class OrderPaymentModel : IOrderPaymentModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IOrderPaymentRepository<IOrderPaymentModel, IOrderPaymentDomainFactory> _repository;

        public OrderPaymentModel(IUnitOfWork unitOfWork, IOrderPaymentRepository<IOrderPaymentModel, IOrderPaymentDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long PaymentId { get; set; }
        public long OrderId { get; set; }
        public string GatewayPaymentId { get; set; }
        public PaymentMethodEnum Method { get; set; }
        public decimal Amount { get; set; }
        public decimal? PaidAmount { get; set; }
        public DateTime DueDate { get; set; }
        public PaymentStatusEnum Status { get; set; }
        public string PixCopyPaste { get; set; }
        public DateTime? PixExpiresAt { get; set; }
        public string BoletoLine { get; set; }
        public string CardBrand { get; set; }
        public string CardLast4 { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime? AppliedAt { get; set; }
        public DateTime? ReversedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public IOrderPaymentModel Insert(IOrderPaymentDomainFactory factory) => _repository.Insert(this, factory);

        public IOrderPaymentModel Update(IOrderPaymentDomainFactory factory) => _repository.Update(this, factory);

        public IOrderPaymentModel GetById(long paymentId, IOrderPaymentDomainFactory factory) => _repository.GetById(paymentId, factory);

        public IOrderPaymentModel GetByGatewayPaymentId(string gatewayPaymentId, IOrderPaymentDomainFactory factory)
            => _repository.GetByGatewayPaymentId(gatewayPaymentId, factory);

        public IList<IOrderPaymentModel> ListByOrder(long orderId, IOrderPaymentDomainFactory factory)
            => _repository.ListByOrder(orderId, factory).ToList();

        public IList<IOrderPaymentModel> ListUnresolved(DateTime olderThan, int max, IOrderPaymentDomainFactory factory)
            => _repository.ListUnresolved(olderThan, max, factory).ToList();

        public IList<IOrderPaymentModel> Search(long networkId, long? userId, long? sellerId, int? status, string keyword,
            DateTime? fromDate, DateTime? toDate, int pageNum, int pageSize, out int totalCount, IOrderPaymentDomainFactory factory)
            => _repository.Search(networkId, userId, sellerId, status, keyword, fromDate, toDate, pageNum, pageSize, out totalCount, factory).ToList();

        public bool TryMarkApplied(long paymentId, DateTime appliedAt, IOrderPaymentDomainFactory factory)
            => _repository.TryMarkApplied(paymentId, appliedAt);
    }
}
