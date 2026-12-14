using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MonexUp.Domain.Impl.Models
{
    public class PaymentEventModel : IPaymentEventModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPaymentEventRepository<IPaymentEventModel, IPaymentEventDomainFactory> _repository;

        public PaymentEventModel(IUnitOfWork unitOfWork, IPaymentEventRepository<IPaymentEventModel, IPaymentEventDomainFactory> repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public long EventId { get; set; }
        public string GatewayEventId { get; set; }
        public string EventType { get; set; }
        public string GatewayPaymentId { get; set; }
        public DateTime ReceivedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string Error { get; set; }

        public bool TryInsert(IPaymentEventDomainFactory factory) => _repository.TryInsert(this, factory);

        public IPaymentEventModel GetByGatewayEventId(string gatewayEventId, IPaymentEventDomainFactory factory)
            => _repository.GetByGatewayEventId(gatewayEventId, factory);

        public void MarkProcessed(string error, IPaymentEventDomainFactory factory) => _repository.MarkProcessed(EventId, error);

        public IList<IPaymentEventModel> ListUnprocessed(DateTime receivedBefore, int max, IPaymentEventDomainFactory factory)
            => _repository.ListUnprocessed(receivedBefore, max, factory).ToList();
    }
}
