using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Settings;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly IUserService _userService;
        private readonly PaymentsSettings _paymentsSettings;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            IUserService userService,
            IOptions<PaymentsSettings> paymentsSettings,
            ILogger<OrderService> logger)
        {
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _userService = userService;
            _paymentsSettings = paymentsSettings.Value;
            _logger = logger;
        }

        public IOrderModel GetById(long orderId)
        {
            return _orderFactory.BuildOrderModel().GetById(orderId, _orderFactory);
        }

        public IOrderModel GetByPublicCode(string publicCode)
        {
            return _orderFactory.BuildOrderModel().GetByPublicCode(publicCode, _orderFactory);
        }

        public IList<IOrderModel> List(long networkId, long? userId, OrderStatusEnum? status)
        {
            return _orderFactory.BuildOrderModel().List(networkId, userId, status, _orderFactory).ToList();
        }

        public IList<PaymentInfo> ListPayments(long orderId)
        {
            return _paymentFactory.BuildOrderPaymentModel().ListByOrder(orderId, _paymentFactory)
                .Select(PaymentMapper.ToInfo).ToList();
        }

        public async Task<OrderInfo> GetOrderInfo(IOrderModel order, bool includePayments = false)
        {
            if (order == null)
                return null;

            string sellerName = null;
            if (order.SellerId.HasValue)
            {
                // A cobrança sobrevive ao vendedor: usuário ausente não derruba a listagem.
                var seller = await _userService.GetByIdAsync(order.SellerId.Value);
                sellerName = seller?.Name;
            }

            var payments = _paymentFactory.BuildOrderPaymentModel().ListByOrder(order.OrderId, _paymentFactory);
            return PaymentMapper.ToInfo(order, sellerName, _paymentsSettings.BuildPayUrl(order.PublicCode), payments, includePayments);
        }

        public async Task<OrderListPagedResult> Search(long networkId, long? userId, long? sellerId, int pageNum)
        {
            if (pageNum < 1) pageNum = 1;
            var model = _orderFactory.BuildOrderModel();
            var orderModels = model.Search(networkId, userId, sellerId, pageNum, out var pageCount, _orderFactory).ToList();
            var orders = new List<OrderInfo>();
            foreach (var x in orderModels)
            {
                orders.Add(await GetOrderInfo(x));
            }
            return new OrderListPagedResult
            {
                Orders = orders,
                PageNum = pageNum,
                PageCount = pageCount
            };
        }
    }
}
