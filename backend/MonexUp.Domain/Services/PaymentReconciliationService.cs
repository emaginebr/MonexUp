using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Payment;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class PaymentReconciliationService : IPaymentReconciliationService
    {
        private const int MAX_UNRESOLVED = 200;
        private const int MAX_EVENTS = 100;
        private const int MAX_SUBSCRIPTIONS = 100;
        private static readonly TimeSpan GRACE = TimeSpan.FromMinutes(2);

        // Cursor das assinaturas conferidas (o worker é um processo só): dá a volta quando a lista acaba.
        private static long _subscriptionCursor;

        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly IPaymentEventDomainFactory _eventFactory;
        private readonly IPaymentApplyService _apply;
        private readonly IPaymentWebhookService _webhook;
        private readonly IPaymentNotificationService _notification;
        private readonly IAsaasAppService _gateway;
        private readonly ILogger<PaymentReconciliationService> _logger;

        public PaymentReconciliationService(
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            IPaymentEventDomainFactory eventFactory,
            IPaymentApplyService apply,
            IPaymentWebhookService webhook,
            IPaymentNotificationService notification,
            IAsaasAppService gateway,
            ILogger<PaymentReconciliationService> logger)
        {
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _eventFactory = eventFactory;
            _apply = apply;
            _webhook = webhook;
            _notification = notification;
            _gateway = gateway;
            _logger = logger;
        }

        public async Task<PaymentReconciliationResult> RunAsync(CancellationToken cancellationToken = default)
        {
            var result = new PaymentReconciliationResult();
            if (!_gateway.IsEnabled)
            {
                _logger.LogInformation("Conciliação de pagamentos ignorada: pagamentos desligados (sem chave).");
                return result;
            }

            await ReprocessEventsAsync(result, cancellationToken);
            await CheckUnresolvedPaymentsAsync(result, cancellationToken);
            await CheckSubscriptionsAsync(result, cancellationToken);

            _logger.LogInformation(
                "Conciliação de pagamentos: {Checked} parcelas conferidas, {Changed} alteradas, {Created} parcelas novas, {Events} eventos refeitos, {Failures} falhas.",
                result.PaymentsChecked, result.PaymentsChanged, result.InstallmentsCreated, result.EventsReprocessed, result.Failures);
            return result;
        }

        private async Task ReprocessEventsAsync(PaymentReconciliationResult result, CancellationToken cancellationToken)
        {
            var cutoff = DateTime.SpecifyKind(DateTime.UtcNow - GRACE, DateTimeKind.Unspecified);
            var pending = _eventFactory.BuildPaymentEventModel().ListUnprocessed(cutoff, MAX_EVENTS, _eventFactory);
            foreach (var paymentEvent in pending)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await _webhook.ProcessAsync(paymentEvent, cancellationToken);
                    result.EventsReprocessed++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.Failures++;
                    _logger.LogError(ex, "Falha ao refazer o aviso {EventId} de pagamento.", paymentEvent.EventId);
                    try
                    {
                        paymentEvent.MarkProcessed(ex.GetType().Name, _eventFactory);
                    }
                    catch (Exception markEx) when (markEx is not OperationCanceledException)
                    {
                        _logger.LogError(markEx, "Falha ao registrar o erro do aviso {EventId}.", paymentEvent.EventId);
                    }
                }
            }
        }

        private async Task CheckUnresolvedPaymentsAsync(PaymentReconciliationResult result, CancellationToken cancellationToken)
        {
            var cutoff = DateTime.SpecifyKind(DateTime.UtcNow - GRACE, DateTimeKind.Unspecified);
            var unresolved = _paymentFactory.BuildOrderPaymentModel().ListUnresolved(cutoff, MAX_UNRESOLVED, _paymentFactory);
            foreach (var payment in unresolved)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var outcome = await _apply.ApplyAsync(payment.GatewayPaymentId, null, cancellationToken);
                    result.PaymentsChecked++;
                    if (outcome.Outcome != PaymentApplyOutcome.NoChange && outcome.Outcome != PaymentApplyOutcome.NotFound)
                        result.PaymentsChanged++;
                }
                catch (AsaasException ex) when (ex.IsMisconfigured)
                {
                    // Chave recusada: o resto da rodada falharia igual.
                    result.Failures++;
                    _logger.LogError("Conciliação interrompida: o provedor recusou a chave (status {Status}).", (int?)ex.StatusCode);
                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.Failures++;
                    _logger.LogError(ex, "Falha ao conciliar a parcela {PaymentId}.", payment.PaymentId);
                }
            }
        }

        private async Task CheckSubscriptionsAsync(PaymentReconciliationResult result, CancellationToken cancellationToken)
        {
            var orders = _orderFactory.BuildOrderModel().ListWithSubscription(_subscriptionCursor, MAX_SUBSCRIPTIONS, _orderFactory);
            _subscriptionCursor = orders.Count < MAX_SUBSCRIPTIONS ? 0 : orders[orders.Count - 1].OrderId;

            foreach (var order in orders)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var local = _paymentFactory.BuildOrderPaymentModel().ListByOrder(order.OrderId, _paymentFactory);
                    // Com parcela em aberto a conciliação acima já cuida dela; só falta achar parcelas novas.
                    if (local.Any(x => x.AppliedAt == null && (x.Status == PaymentStatusEnum.Pending || x.Status == PaymentStatusEnum.Overdue)))
                        continue;

                    var remote = await _gateway.ListSubscriptionPaymentsAsync(order.GatewaySubscriptionId, 0, 50, cancellationToken);
                    foreach (var item in remote?.Data ?? new List<AsaasPaymentInfo>())
                    {
                        var known = local.Any(x => x.GatewayPaymentId == item.Id);
                        if (known)
                            continue;

                        var ensured = await _apply.EnsureLocalAsync(item, order, cancellationToken);
                        if (ensured == null || !ensured.Created)
                            continue;

                        result.InstallmentsCreated++;
                        await _apply.ApplyAsync(item.Id, item, cancellationToken);
                        await _notification.NotifyNewInstallmentAsync(ensured.Payment, cancellationToken);
                    }
                }
                catch (AsaasException ex) when (ex.IsMisconfigured)
                {
                    result.Failures++;
                    _logger.LogError("Conciliação de assinaturas interrompida: o provedor recusou a chave (status {Status}).", (int?)ex.StatusCode);
                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.Failures++;
                    _logger.LogError(ex, "Falha ao conciliar as parcelas da cobrança {OrderId}.", order.OrderId);
                }
            }
        }
    }
}
