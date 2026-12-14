using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Settings;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class ChargeService : IChargeService
    {
        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IUserService _userService;
        private readonly IAsaasAppService _gateway;
        private readonly IPaymentNotificationService _notification;
        private readonly PaymentsSettings _payments;
        private readonly ILogger<ChargeService> _logger;

        public ChargeService(
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IUserService userService,
            IAsaasAppService gateway,
            IPaymentNotificationService notification,
            IOptions<PaymentsSettings> payments,
            ILogger<ChargeService> logger)
        {
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _userNetworkFactory = userNetworkFactory;
            _userService = userService;
            _gateway = gateway;
            _notification = notification;
            _payments = payments.Value;
            _logger = logger;
        }

        public async Task<ChargeCreatedInfo> CreateAsync(ChargeInsertInfo info, long sellerId, CancellationToken cancellationToken = default)
        {
            if (info == null)
                throw PaymentFlowException.InvalidRequest();
            if (!_gateway.IsEnabled)
                throw PaymentFlowException.Unavailable();

            var membership = _userNetworkFactory.BuildUserNetworkModel().Get(info.NetworkId, sellerId, _userNetworkFactory);
            if (membership == null || membership.Status != UserNetworkStatusEnum.Active || membership.Role < UserRoleEnum.User)
                throw PaymentFlowException.Forbidden();

            var today = BusinessClock.Today();
            var recurring = info.Frequency != ChargeFrequencyEnum.OneTime;
            var start = recurring ? (info.StartDate ?? today).Date : today;
            if (recurring && start < today)
                throw PaymentFlowException.InvalidRequest();

            var email = info.CustomerEmail.Trim().ToLowerInvariant();
            var customerUser = await _userService.GetByEmailAsync(email);

            var order = _orderFactory.BuildOrderModel();
            order.NetworkId = info.NetworkId;
            order.SellerId = sellerId;
            order.UserId = customerUser?.UserId;
            order.CustomerName = info.CustomerName.Trim();
            order.CustomerEmail = email;
            order.CustomerDocument = new string(info.CustomerDocument.Where(char.IsDigit).ToArray());
            order.CustomerPhone = string.IsNullOrWhiteSpace(info.CustomerPhone)
                ? null
                : new string(info.CustomerPhone.Where(char.IsDigit).ToArray());
            order.Description = info.Description.Trim();
            order.Amount = decimal.Round(info.Amount, 2);
            order.Frequency = info.Frequency;
            order.StartDate = DateTime.SpecifyKind(start, DateTimeKind.Unspecified);
            order.PublicCode = NewPublicCode();
            order.Status = OrderStatusEnum.Pending;
            var saved = order.Insert(_orderFactory);

            // O link vai por email assim que a cobrança existe; sem token de email só avisa no log.
            await _notification.SendPayLinkAsync(saved, cancellationToken);

            return new ChargeCreatedInfo
            {
                OrderId = saved.OrderId,
                PublicCode = saved.PublicCode,
                PayUrl = _payments.BuildPayUrl(saved.PublicCode)
            };
        }

        public async Task<string> CancelAsync(long orderId, long callerUserId, bool callerIsAdmin, CancellationToken cancellationToken = default)
        {
            var order = LoadAuthorized(orderId, callerUserId, callerIsAdmin);

            if (order.Status == OrderStatusEnum.Canceled)
                return order.Status.ToWire();
            if (order.Frequency == ChargeFrequencyEnum.OneTime
                && (order.Status == OrderStatusEnum.Paid || order.Status == OrderStatusEnum.Refunded))
                throw PaymentFlowException.AlreadyPaid();

            var payments = _paymentFactory.BuildOrderPaymentModel().ListByOrder(order.OrderId, _paymentFactory);
            var open = payments
                .Where(x => x.AppliedAt == null && (x.Status == PaymentStatusEnum.Pending || x.Status == PaymentStatusEnum.Overdue))
                .ToList();
            var hasSubscription = !string.IsNullOrWhiteSpace(order.GatewaySubscriptionId);

            if ((hasSubscription || open.Count > 0) && !_gateway.IsEnabled)
                throw PaymentFlowException.Unavailable();

            try
            {
                if (hasSubscription)
                    await _gateway.DeleteSubscriptionAsync(order.GatewaySubscriptionId, cancellationToken);
                foreach (var payment in open)
                    await _gateway.CancelPaymentAsync(payment.GatewayPaymentId, cancellationToken);
            }
            catch (AsaasException ex)
            {
                _logger.LogError(ex, "Falha ao cancelar a cobrança {OrderId} no provedor (status {Status}).", order.OrderId, (int?)ex.StatusCode);
                throw PaymentFlowException.ProviderError(ex);
            }

            foreach (var payment in open)
            {
                payment.Status = PaymentStatusEnum.Canceled;
                payment.Update(_paymentFactory);
            }

            order.Status = OrderStatusEnum.Canceled;
            order.CanceledAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            order.Update(_orderFactory);
            return order.Status.ToWire();
        }

        public async Task ResendAsync(long orderId, long callerUserId, bool callerIsAdmin, CancellationToken cancellationToken = default)
        {
            var order = LoadAuthorized(orderId, callerUserId, callerIsAdmin);

            if (order.Status == OrderStatusEnum.Paid || order.Status == OrderStatusEnum.Refunded)
                throw PaymentFlowException.AlreadyPaid();
            if (order.Status == OrderStatusEnum.Canceled || order.Status == OrderStatusEnum.UnderReview)
                throw PaymentFlowException.InvalidRequest();

            await _notification.SendPayLinkAsync(order, cancellationToken);
        }

        /// <summary>Criador, gestor da rede (NetworkManager/Administrator da rede) ou admin global.</summary>
        private IOrderModel LoadAuthorized(long orderId, long callerUserId, bool callerIsAdmin)
        {
            var order = _orderFactory.BuildOrderModel().GetById(orderId, _orderFactory);
            if (order == null)
                throw PaymentFlowException.NotFound();

            if (callerIsAdmin || order.SellerId == callerUserId)
                return order;

            var membership = _userNetworkFactory.BuildUserNetworkModel().Get(order.NetworkId, callerUserId, _userNetworkFactory);
            if (membership != null
                && membership.Status == UserNetworkStatusEnum.Active
                && membership.Role >= UserRoleEnum.NetworkManager)
                return order;

            throw PaymentFlowException.Forbidden();
        }

        public static string NewPublicCode()
        {
            var bytes = RandomNumberGenerator.GetBytes(18);
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }
    }
}
