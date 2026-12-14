using Microsoft.EntityFrameworkCore;
using Core.Domain.Repository;
using DB.Infra.Context;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Payment;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class OrderPaymentRepository : IOrderPaymentRepository<IOrderPaymentModel, IOrderPaymentDomainFactory>
    {
        private readonly MonexUpContext _ccsContext;

        public OrderPaymentRepository(MonexUpContext ccsContext)
        {
            _ccsContext = ccsContext;
        }

        private static IOrderPaymentModel DbToModel(IOrderPaymentDomainFactory factory, OrderPayment row)
        {
            var md = factory.BuildOrderPaymentModel();
            md.PaymentId = row.PaymentId;
            md.OrderId = row.OrderId;
            md.GatewayPaymentId = row.GatewayPaymentId;
            md.Method = (PaymentMethodEnum)row.Method;
            md.Amount = row.Amount;
            md.PaidAmount = row.PaidAmount;
            md.DueDate = row.DueDate;
            md.Status = (PaymentStatusEnum)row.Status;
            md.PixCopyPaste = row.PixCopyPaste;
            md.PixExpiresAt = row.PixExpiresAt;
            md.BoletoLine = row.BoletoLine;
            md.CardBrand = row.CardBrand;
            md.CardLast4 = row.CardLast4;
            md.PaidAt = row.PaidAt;
            md.AppliedAt = row.AppliedAt;
            md.ReversedAt = row.ReversedAt;
            md.CreatedAt = row.CreatedAt;
            md.UpdatedAt = row.UpdatedAt;
            return md;
        }

        // AppliedAt não é copiado: só TryMarkApplied (UPDATE atômico) o altera.
        private static void ModelToDb(IOrderPaymentModel md, OrderPayment row)
        {
            row.OrderId = md.OrderId;
            row.GatewayPaymentId = md.GatewayPaymentId;
            row.Method = (int)md.Method;
            row.Amount = md.Amount;
            row.PaidAmount = md.PaidAmount;
            row.DueDate = md.DueDate.Date;
            row.Status = (int)md.Status;
            row.PixCopyPaste = md.PixCopyPaste;
            row.PixExpiresAt = md.PixExpiresAt;
            row.BoletoLine = md.BoletoLine;
            row.CardBrand = md.CardBrand;
            row.CardLast4 = md.CardLast4;
            row.PaidAt = md.PaidAt;
            row.ReversedAt = md.ReversedAt;
        }

        public IOrderPaymentModel Insert(IOrderPaymentModel model, IOrderPaymentDomainFactory factory)
        {
            var row = new OrderPayment();
            ModelToDb(model, row);
            row.CreatedAt = OrderRepository.DbNow();
            row.UpdatedAt = row.CreatedAt;
            _ccsContext.Add(row);
            _ccsContext.SaveChanges();
            model.PaymentId = row.PaymentId;
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IOrderPaymentModel Update(IOrderPaymentModel model, IOrderPaymentDomainFactory factory)
        {
            var row = _ccsContext.OrderPayments.Find(model.PaymentId);
            if (row == null)
                return null;
            ModelToDb(model, row);
            row.UpdatedAt = OrderRepository.DbNow();
            _ccsContext.OrderPayments.Update(row);
            _ccsContext.SaveChanges();
            model.AppliedAt = row.AppliedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IOrderPaymentModel GetById(long paymentId, IOrderPaymentDomainFactory factory)
        {
            var row = _ccsContext.OrderPayments.Find(paymentId);
            return row == null ? null : DbToModel(factory, row);
        }

        public IOrderPaymentModel GetByGatewayPaymentId(string gatewayPaymentId, IOrderPaymentDomainFactory factory)
        {
            if (string.IsNullOrWhiteSpace(gatewayPaymentId))
                return null;
            var row = _ccsContext.OrderPayments.FirstOrDefault(x => x.GatewayPaymentId == gatewayPaymentId);
            return row == null ? null : DbToModel(factory, row);
        }

        public IEnumerable<IOrderPaymentModel> ListByOrder(long orderId, IOrderPaymentDomainFactory factory)
        {
            return _ccsContext.OrderPayments
                .Where(x => x.OrderId == orderId)
                .OrderBy(x => x.DueDate).ThenBy(x => x.PaymentId)
                .ToList()
                .Select(x => DbToModel(factory, x));
        }

        public IEnumerable<IOrderPaymentModel> ListUnresolved(DateTime olderThan, int max, IOrderPaymentDomainFactory factory)
        {
            var pending = (int)PaymentStatusEnum.Pending;
            var overdue = (int)PaymentStatusEnum.Overdue;
            return _ccsContext.OrderPayments
                .Where(x => (x.Status == pending || x.Status == overdue) && x.CreatedAt < olderThan)
                .OrderByDescending(x => x.PaymentId)
                .Take(max)
                .ToList()
                .Select(x => DbToModel(factory, x));
        }

        public IEnumerable<IOrderPaymentModel> Search(long networkId, long? userId, long? sellerId, int? status, string keyword,
            DateTime? fromDate, DateTime? toDate, int pageNum, int pageSize, out int totalCount, IOrderPaymentDomainFactory factory)
        {
            var q = from p in _ccsContext.OrderPayments
                    join o in _ccsContext.Orders on p.OrderId equals o.OrderId
                    where o.NetworkId == networkId
                    select new { p, o };

            if (userId.HasValue && userId.Value > 0)
                q = q.Where(x => x.o.UserId == userId.Value);
            if (sellerId.HasValue && sellerId.Value > 0)
                q = q.Where(x => x.o.SellerId == sellerId.Value);
            if (status.HasValue)
                q = q.Where(x => x.p.Status == status.Value);
            if (fromDate.HasValue)
                q = q.Where(x => x.p.CreatedAt >= fromDate.Value);
            if (toDate.HasValue)
                q = q.Where(x => x.p.CreatedAt <= toDate.Value);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                var sellerIds = _ccsContext.Users
                    .Where(u => u.Name.ToLower().Contains(kw))
                    .Select(u => u.UserId);
                q = q.Where(x => x.o.CustomerName.ToLower().Contains(kw)
                    || x.o.CustomerEmail.ToLower().Contains(kw)
                    || x.o.Description.ToLower().Contains(kw)
                    || (x.o.SellerId.HasValue && sellerIds.Contains(x.o.SellerId.Value)));
            }

            totalCount = q.Count();
            if (pageNum < 1) pageNum = 1;
            var rows = q.OrderByDescending(x => x.p.CreatedAt).ThenByDescending(x => x.p.PaymentId)
                .Skip((pageNum - 1) * pageSize).Take(pageSize)
                .Select(x => x.p)
                .ToList();
            return rows.Select(x => DbToModel(factory, x)).ToList();
        }

        public bool TryMarkApplied(long paymentId, DateTime appliedAt)
        {
            var at = DateTime.SpecifyKind(appliedAt, DateTimeKind.Unspecified);
            var affected = _ccsContext.Database.ExecuteSqlInterpolated(
                $"UPDATE monexup_order_payments SET applied_at = {at}, updated_at = {at} WHERE payment_id = {paymentId} AND applied_at IS NULL");
            return affected == 1;
        }
    }
}
