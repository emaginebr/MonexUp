using System;
using System.Collections.Generic;
using System.Linq;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;

namespace MonexUp.Domain.Impl.Services
{
    /// <summary>Converte modelos de cobrança/parcela nos contratos públicos (sem ids do provedor).</summary>
    public static class PaymentMapper
    {
        /// <summary>CPF -> ***.***.789-**; CNPJ -> **.***.***/0001-**. Nunca devolve o documento inteiro.</summary>
        public static string MaskDocument(string document)
        {
            var digits = new string((document ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 11)
                return $"***.***.{digits.Substring(6, 3)}-**";
            if (digits.Length == 14)
                return $"**.***.***/{digits.Substring(8, 4)}-**";
            return "***";
        }

        public static CardDisplayInfo ToCard(string brand, string last4)
        {
            if (string.IsNullOrWhiteSpace(last4))
                return null;
            return new CardDisplayInfo { Brand = brand, Last4 = last4 };
        }

        public static PaymentInfo ToInfo(IOrderPaymentModel p)
        {
            return new PaymentInfo
            {
                PaymentId = p.PaymentId,
                Method = p.Method,
                Amount = p.Amount,
                PaidAmount = p.PaidAmount,
                DueDate = p.DueDate,
                Status = p.Status,
                PaidAt = p.PaidAt,
                Card = ToCard(p.CardBrand, p.CardLast4)
            };
        }

        public static void Fill(PaymentListItemInfo target, IOrderPaymentModel p, IOrderModel order, string sellerName)
        {
            target.PaymentId = p.PaymentId;
            target.Method = p.Method;
            target.Amount = p.Amount;
            target.PaidAmount = p.PaidAmount;
            target.DueDate = p.DueDate;
            target.Status = p.Status;
            target.PaidAt = p.PaidAt;
            target.Card = ToCard(p.CardBrand, p.CardLast4);
            target.OrderId = order.OrderId;
            target.CustomerName = order.CustomerName;
            target.Description = order.Description;
            target.NetworkId = order.NetworkId;
            target.SellerName = sellerName;
        }

        /// <summary>Próximo vencimento: parcela em aberto, ou a próxima da recorrência ativa.</summary>
        public static DateTime? NextDueDate(IOrderModel order, IList<IOrderPaymentModel> payments)
        {
            if (order.Status == OrderStatusEnum.Canceled || order.Status == OrderStatusEnum.Refunded
                || order.Status == OrderStatusEnum.Paid)
                return null;

            var open = payments
                .Where(x => x.Status == PaymentStatusEnum.Pending || x.Status == PaymentStatusEnum.Overdue)
                .OrderBy(x => x.DueDate)
                .FirstOrDefault();
            if (open != null)
                return open.DueDate;

            if (order.Frequency == ChargeFrequencyEnum.OneTime)
                return payments.Count == 0 ? order.StartDate : (DateTime?)null;

            var last = payments.OrderByDescending(x => x.DueDate).FirstOrDefault();
            return last == null ? order.StartDate : last.DueDate.AddMonths((int)order.Frequency);
        }

        public static OrderInfo ToInfo(IOrderModel order, string sellerName, string payUrl, IList<IOrderPaymentModel> payments, bool includePayments)
        {
            payments ??= new List<IOrderPaymentModel>();
            return new OrderInfo
            {
                OrderId = order.OrderId,
                NetworkId = order.NetworkId,
                SellerId = order.SellerId,
                SellerName = sellerName,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                CustomerDocumentMasked = MaskDocument(order.CustomerDocument),
                Description = order.Description,
                Amount = order.Amount,
                Frequency = order.Frequency,
                StartDate = order.StartDate,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                Card = ToCard(order.CardBrand, order.CardLast4),
                PayUrl = payUrl,
                CreatedAt = order.CreatedAt,
                NextDueDate = NextDueDate(order, payments),
                ProductId = order.ProductId,
                ProductCode = order.ProductCode,
                ProductName = order.ProductName,
                DeliveryAmount = order.DeliveryAmount,
                IsDonation = order.IsDonation,
                Payments = includePayments ? payments.Select(ToInfo).ToList() : null
            };
        }
    }
}
