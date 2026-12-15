using Core.Domain.Repository;
using DB.Infra.Context;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Product;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class OrderRepository : IOrderRepository<IOrderModel, IOrderDomainFactory>
    {
        private const int PAGE_SIZE = 15;

        private readonly MonexUpContext _ccsContext;

        public OrderRepository(MonexUpContext ccsContext)
        {
            _ccsContext = ccsContext;
        }

        internal static DateTime DbNow() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

        private IOrderModel DbToModel(IOrderDomainFactory factory, Order row)
        {
            var md = factory.BuildOrderModel();
            md.OrderId = row.OrderId;
            md.NetworkId = row.NetworkId;
            md.SellerId = row.SellerId;
            md.UserId = row.UserId;
            md.CustomerName = row.CustomerName;
            md.CustomerEmail = row.CustomerEmail;
            md.CustomerDocument = row.CustomerDocument;
            md.CustomerPhone = row.CustomerPhone;
            md.Description = row.Description;
            md.Amount = row.Amount;
            md.Frequency = (ChargeFrequencyEnum)row.Frequency;
            md.StartDate = row.StartDate;
            md.PublicCode = row.PublicCode;
            md.Status = (OrderStatusEnum)row.Status;
            md.PaymentMethod = row.PaymentMethod.HasValue ? (PaymentMethodEnum)row.PaymentMethod.Value : (PaymentMethodEnum?)null;
            md.GatewayCustomerId = row.GatewayCustomerId;
            md.GatewaySubscriptionId = row.GatewaySubscriptionId;
            md.CardBrand = row.CardBrand;
            md.CardLast4 = row.CardLast4;
            md.CanceledAt = row.CanceledAt;
            md.ProductId = row.ProductId;
            md.ProductCode = row.ProductCode;
            md.ProductName = row.ProductName;
            md.DeliveryAmount = row.DeliveryAmount;
            md.CommissionType = row.CommissionType.HasValue ? (ProductCommissionTypeEnum)row.CommissionType.Value : (ProductCommissionTypeEnum?)null;
            md.CommissionValue = row.CommissionValue;
            md.IsDonation = row.IsDonation;
            md.CreatedAt = row.CreatedAt;
            md.UpdatedAt = row.UpdatedAt;
            return md;
        }

        private void ModelToDb(IOrderModel md, Order row)
        {
            row.NetworkId = md.NetworkId;
            row.SellerId = md.SellerId;
            row.UserId = md.UserId;
            row.CustomerName = md.CustomerName;
            row.CustomerEmail = md.CustomerEmail;
            row.CustomerDocument = md.CustomerDocument;
            row.CustomerPhone = md.CustomerPhone;
            row.Description = md.Description;
            row.Amount = md.Amount;
            row.Frequency = (int)md.Frequency;
            row.StartDate = md.StartDate.Date;
            row.PublicCode = md.PublicCode;
            row.Status = (int)md.Status;
            row.PaymentMethod = md.PaymentMethod.HasValue ? (int)md.PaymentMethod.Value : (int?)null;
            row.GatewayCustomerId = md.GatewayCustomerId;
            row.GatewaySubscriptionId = md.GatewaySubscriptionId;
            row.CardBrand = md.CardBrand;
            row.CardLast4 = md.CardLast4;
            row.CanceledAt = md.CanceledAt;
            row.ProductId = md.ProductId;
            row.ProductCode = md.ProductCode;
            row.ProductName = md.ProductName;
            row.DeliveryAmount = md.DeliveryAmount;
            row.CommissionType = md.CommissionType.HasValue ? (int)md.CommissionType.Value : (int?)null;
            row.CommissionValue = md.CommissionValue;
            row.IsDonation = md.IsDonation;
        }

        public IEnumerable<IOrderModel> Search(long networkId, long? userId, long? sellerId, int pageNum, out int pageCount, IOrderDomainFactory factory)
        {
            var q = _ccsContext.Orders.Where(x => x.NetworkId == networkId);
            if (userId.HasValue && userId.Value > 0)
            {
                q = q.Where(x => x.UserId == userId.Value);
            }
            if (sellerId.HasValue && sellerId.Value > 0)
            {
                q = q.Where(x => x.SellerId == sellerId.Value);
            }
            var pages = (double)q.Count() / PAGE_SIZE;
            pageCount = Convert.ToInt32(Math.Ceiling(pages));
            if (pageNum < 1) pageNum = 1;
            var rows = q.OrderByDescending(x => x.CreatedAt)
                .Skip((pageNum - 1) * PAGE_SIZE).Take(PAGE_SIZE).ToList();
            return rows.Select(x => DbToModel(factory, x));
        }

        public IOrderModel Insert(IOrderModel model, IOrderDomainFactory factory)
        {
            var row = new Order();
            ModelToDb(model, row);
            row.CreatedAt = DbNow();
            row.UpdatedAt = row.CreatedAt;
            _ccsContext.Add(row);
            _ccsContext.SaveChanges();
            model.OrderId = row.OrderId;
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IOrderModel Update(IOrderModel model, IOrderDomainFactory factory)
        {
            var row = _ccsContext.Orders.Find(model.OrderId);
            if (row == null)
                return null;
            // CreatedAt e PublicCode são imutáveis.
            var publicCode = row.PublicCode;
            ModelToDb(model, row);
            row.PublicCode = publicCode;
            row.UpdatedAt = DbNow();
            _ccsContext.Orders.Update(row);
            _ccsContext.SaveChanges();
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IEnumerable<IOrderModel> List(long networkId, long? userId, int status, IOrderDomainFactory factory)
        {
            var q = _ccsContext.Orders.AsQueryable();
            if (networkId > 0)
            {
                q = q.Where(x => x.NetworkId == networkId);
            }
            if (userId.HasValue && userId.Value > 0)
            {
                q = q.Where(x => x.UserId == userId.Value);
            }
            if (status > 0)
            {
                q = q.Where(x => x.Status == status);
            }
            return q.OrderByDescending(x => x.CreatedAt).ToList().Select(x => DbToModel(factory, x));
        }

        public IOrderModel GetById(long id, IOrderDomainFactory factory)
        {
            var row = _ccsContext.Orders.Find(id);
            if (row == null)
                return null;
            return DbToModel(factory, row);
        }

        public IOrderModel GetByPublicCode(string publicCode, IOrderDomainFactory factory)
        {
            if (string.IsNullOrWhiteSpace(publicCode))
                return null;
            var row = _ccsContext.Orders.FirstOrDefault(x => x.PublicCode == publicCode);
            if (row == null)
                return null;
            return DbToModel(factory, row);
        }

        public IEnumerable<IOrderModel> ListWithSubscription(long afterOrderId, int max, IOrderDomainFactory factory)
        {
            var canceled = (int)OrderStatusEnum.Canceled;
            var refunded = (int)OrderStatusEnum.Refunded;
            return _ccsContext.Orders
                .Where(x => x.OrderId > afterOrderId && x.GatewaySubscriptionId != null
                            && x.Status != canceled && x.Status != refunded)
                .OrderBy(x => x.OrderId)
                .Take(max)
                .ToList()
                .Select(x => DbToModel(factory, x));
        }

        public IOrderModel GetByGatewaySubscriptionId(string gatewaySubscriptionId, IOrderDomainFactory factory)
        {
            if (string.IsNullOrWhiteSpace(gatewaySubscriptionId))
                return null;
            var row = _ccsContext.Orders.FirstOrDefault(x => x.GatewaySubscriptionId == gatewaySubscriptionId);
            if (row == null)
                return null;
            return DbToModel(factory, row);
        }
    }
}
