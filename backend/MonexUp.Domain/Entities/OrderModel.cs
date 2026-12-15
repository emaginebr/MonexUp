using Core.Domain;
using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Product;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MonexUp.Domain.Impl.Models
{
    public class OrderModel : IOrderModel
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IOrderRepository<IOrderModel, IOrderDomainFactory> _repositoryOrder;

        public OrderModel(
            IUnitOfWork unitOfWork,
            IOrderRepository<IOrderModel, IOrderDomainFactory> repositoryOrder
        )
        {
            _unitOfWork = unitOfWork;
            _repositoryOrder = repositoryOrder;
        }

        public long OrderId { get; set; }
        public long NetworkId { get; set; }
        public long? SellerId { get; set; }
        public long? UserId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerDocument { get; set; }
        public string CustomerPhone { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public ChargeFrequencyEnum Frequency { get; set; }
        public DateTime StartDate { get; set; }
        public string PublicCode { get; set; }
        public OrderStatusEnum Status { get; set; }
        public PaymentMethodEnum? PaymentMethod { get; set; }
        public string GatewayCustomerId { get; set; }
        public string GatewaySubscriptionId { get; set; }
        public string CardBrand { get; set; }
        public string CardLast4 { get; set; }
        public DateTime? CanceledAt { get; set; }
        public long? ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public decimal DeliveryAmount { get; set; }
        public ProductCommissionTypeEnum? CommissionType { get; set; }
        public decimal? CommissionValue { get; set; }
        public bool IsDonation { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public IOrderModel Insert(IOrderDomainFactory factory)
        {
            return _repositoryOrder.Insert(this, factory);
        }

        public IOrderModel Update(IOrderDomainFactory factory)
        {
            return _repositoryOrder.Update(this, factory);
        }

        public IEnumerable<IOrderModel> List(long networkId, long? userId, OrderStatusEnum? status, IOrderDomainFactory factory)
        {
            return _repositoryOrder.List(networkId, userId, status.HasValue ? (int)status.Value : 0, factory);
        }

        public IOrderModel GetById(long id, IOrderDomainFactory factory)
        {
            return _repositoryOrder.GetById(id, factory);
        }

        public IOrderModel GetByPublicCode(string publicCode, IOrderDomainFactory factory)
        {
            return _repositoryOrder.GetByPublicCode(publicCode, factory);
        }

        public IOrderModel GetByGatewaySubscriptionId(string gatewaySubscriptionId, IOrderDomainFactory factory)
        {
            return _repositoryOrder.GetByGatewaySubscriptionId(gatewaySubscriptionId, factory);
        }

        public IList<IOrderModel> ListWithSubscription(long afterOrderId, int max, IOrderDomainFactory factory)
        {
            return _repositoryOrder.ListWithSubscription(afterOrderId, max, factory).ToList();
        }

        public IEnumerable<IOrderModel> Search(long networkId, long? userId, long? sellerId, int pageNum, out int pageCount, IOrderDomainFactory factory)
        {
            return _repositoryOrder.Search(networkId, userId, sellerId, pageNum, out pageCount, factory);
        }
    }
}
