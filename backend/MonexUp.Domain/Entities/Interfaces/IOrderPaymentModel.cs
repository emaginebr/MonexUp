using MonexUp.Domain.Interfaces.Factory;
using MonexUp.DTO.Payment;
using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Parcela de uma cobrança (monexup_order_payments).</summary>
    public interface IOrderPaymentModel
    {
        long PaymentId { get; set; }
        long OrderId { get; set; }
        /// <summary>Id no provedor. Nunca sai da API.</summary>
        string GatewayPaymentId { get; set; }
        PaymentMethodEnum Method { get; set; }
        decimal Amount { get; set; }
        decimal? PaidAmount { get; set; }
        DateTime DueDate { get; set; }
        PaymentStatusEnum Status { get; set; }
        string PixCopyPaste { get; set; }
        DateTime? PixExpiresAt { get; set; }
        string BoletoLine { get; set; }
        string CardBrand { get; set; }
        string CardLast4 { get; set; }
        DateTime? PaidAt { get; set; }
        DateTime? AppliedAt { get; set; }
        DateTime? ReversedAt { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        IOrderPaymentModel Insert(IOrderPaymentDomainFactory factory);
        IOrderPaymentModel Update(IOrderPaymentDomainFactory factory);
        IOrderPaymentModel GetById(long paymentId, IOrderPaymentDomainFactory factory);
        IOrderPaymentModel GetByGatewayPaymentId(string gatewayPaymentId, IOrderPaymentDomainFactory factory);
        IList<IOrderPaymentModel> ListByOrder(long orderId, IOrderPaymentDomainFactory factory);
        /// <summary>Parcelas ainda não resolvidas (Pending/Overdue) criadas antes de <paramref name="olderThan"/>, para a conciliação.</summary>
        IList<IOrderPaymentModel> ListUnresolved(DateTime olderThan, int max, IOrderPaymentDomainFactory factory);
        /// <summary>
        /// Busca paginada de parcelas por rede. <paramref name="userId"/>/<paramref name="sellerId"/> restringem pelo papel do chamador.
        /// </summary>
        IList<IOrderPaymentModel> Search(long networkId, long? userId, long? sellerId, int? status, string keyword,
            DateTime? fromDate, DateTime? toDate, int pageNum, int pageSize, out int totalCount, IOrderPaymentDomainFactory factory);
        /// <summary>Marca a parcela como aplicada (comissões/estado) uma única vez. Devolve false se já havia sido aplicada.</summary>
        bool TryMarkApplied(long paymentId, DateTime appliedAt, IOrderPaymentDomainFactory factory);
    }
}
