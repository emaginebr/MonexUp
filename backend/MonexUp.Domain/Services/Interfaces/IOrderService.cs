using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IOrderService
    {
        IList<IOrderModel> List(long networkId, long? userId, OrderStatusEnum? status);
        Task<OrderListPagedResult> Search(long networkId, long? userId, long? sellerId, int pageNum);
        IOrderModel GetById(long orderId);
        IOrderModel GetByPublicCode(string publicCode);
        /// <summary>Monta o contrato público. <paramref name="includePayments"/> só no getById.</summary>
        Task<OrderInfo> GetOrderInfo(IOrderModel order, bool includePayments = false);
        IList<PaymentInfo> ListPayments(long orderId);
    }
}
