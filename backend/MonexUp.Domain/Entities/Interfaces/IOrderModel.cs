using MonexUp.Domain.Interfaces.Factory;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Product;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Cobrança (monexup_orders).</summary>
    public interface IOrderModel
    {
        long OrderId { get; set; }
        long NetworkId { get; set; }
        long? SellerId { get; set; }
        long? UserId { get; set; }
        string CustomerName { get; set; }
        string CustomerEmail { get; set; }
        string CustomerDocument { get; set; }
        string CustomerPhone { get; set; }
        string Description { get; set; }
        decimal Amount { get; set; }
        ChargeFrequencyEnum Frequency { get; set; }
        DateTime StartDate { get; set; }
        string PublicCode { get; set; }
        OrderStatusEnum Status { get; set; }
        PaymentMethodEnum? PaymentMethod { get; set; }
        string GatewayCustomerId { get; set; }
        string GatewaySubscriptionId { get; set; }
        string CardBrand { get; set; }
        string CardLast4 { get; set; }
        DateTime? CanceledAt { get; set; }
        /// <summary>Cópia do produto no momento da cobrança. Nulo em cobranças anteriores à spec 022.</summary>
        long? ProductId { get; set; }
        string ProductCode { get; set; }
        string ProductName { get; set; }
        decimal DeliveryAmount { get; set; }
        /// <summary>1 porcentagem, 2 fixo; nulo = regra antiga (rede/perfil).</summary>
        ProductCommissionTypeEnum? CommissionType { get; set; }
        decimal? CommissionValue { get; set; }
        bool IsDonation { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        IEnumerable<IOrderModel> List(long networkId, long? userId, OrderStatusEnum? status, IOrderDomainFactory factory);
        IEnumerable<IOrderModel> Search(long networkId, long? userId, long? sellerId, int pageNum, out int pageCount, IOrderDomainFactory factory);
        IOrderModel GetById(long id, IOrderDomainFactory factory);
        IOrderModel GetByPublicCode(string publicCode, IOrderDomainFactory factory);
        IOrderModel GetByGatewaySubscriptionId(string gatewaySubscriptionId, IOrderDomainFactory factory);
        IList<IOrderModel> ListWithSubscription(long afterOrderId, int max, IOrderDomainFactory factory);
        IOrderModel Insert(IOrderDomainFactory factory);
        IOrderModel Update(IOrderDomainFactory factory);
    }
}
