using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class PaymentWebhookService : IPaymentWebhookService
    {
        private const string EVENT_PAYMENT_CREATED = "PAYMENT_CREATED";

        private readonly IPaymentEventDomainFactory _eventFactory;
        private readonly IPaymentApplyService _apply;
        private readonly IPaymentNotificationService _notification;
        private readonly IAsaasAppService _gateway;
        private readonly ILogger<PaymentWebhookService> _logger;

        public PaymentWebhookService(
            IPaymentEventDomainFactory eventFactory,
            IPaymentApplyService apply,
            IPaymentNotificationService notification,
            IAsaasAppService gateway,
            ILogger<PaymentWebhookService> logger)
        {
            _eventFactory = eventFactory;
            _apply = apply;
            _notification = notification;
            _gateway = gateway;
            _logger = logger;
        }

        public async Task ReceiveAsync(AsaasWebhookEvent webhookEvent, CancellationToken cancellationToken = default)
        {
            if (webhookEvent == null || string.IsNullOrWhiteSpace(webhookEvent.Event))
            {
                _logger.LogInformation("Aviso de pagamento sem tipo de evento; ignorado.");
                return;
            }

            var paymentId = webhookEvent.Payment?.Id;
            var model = _eventFactory.BuildPaymentEventModel();
            model.GatewayEventId = Truncate(string.IsNullOrWhiteSpace(webhookEvent.Id)
                ? FallbackEventId(webhookEvent.Event, paymentId, webhookEvent.DateCreated)
                : webhookEvent.Id, 64);
            model.EventType = Truncate(webhookEvent.Event, 60);
            model.GatewayPaymentId = Truncate(paymentId, 64);

            bool inserted;
            try
            {
                inserted = model.TryInsert(_eventFactory);
            }
            catch (Exception ex)
            {
                // Sem registrar o evento não há idempotência; a conciliação cobre a parcela.
                _logger.LogError(ex, "Falha ao registrar o aviso {EventType} de pagamento.", model.EventType);
                return;
            }

            if (!inserted)
            {
                _logger.LogInformation("Aviso {EventType} repetido; ignorado.", model.EventType);
                return;
            }

            var stored = model;
            try
            {
                await RouteAsync(stored.EventType, stored.GatewayPaymentId, cancellationToken);
                stored.MarkProcessed(null, _eventFactory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao processar o aviso {EventType} de pagamento; fica para a conciliação.", stored.EventType);
                SafeMarkFailed(stored, ex);
            }
        }

        public async Task ProcessAsync(IPaymentEventModel paymentEvent, CancellationToken cancellationToken = default)
        {
            await RouteAsync(paymentEvent.EventType, paymentEvent.GatewayPaymentId, cancellationToken);
            paymentEvent.MarkProcessed(null, _eventFactory);
        }

        private void SafeMarkFailed(IPaymentEventModel stored, Exception ex)
        {
            try
            {
                stored.MarkProcessed(Truncate(ex.GetType().Name, 200), _eventFactory);
            }
            catch (Exception markEx)
            {
                _logger.LogError(markEx, "Falha ao registrar o erro do aviso {EventType}.", stored.EventType);
            }
        }

        private async Task RouteAsync(string eventType, string gatewayPaymentId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(eventType) || !eventType.StartsWith("PAYMENT_", StringComparison.Ordinal))
            {
                _logger.LogInformation("Aviso {EventType} sem tratamento; ignorado.", eventType);
                return;
            }
            if (string.IsNullOrWhiteSpace(gatewayPaymentId))
            {
                _logger.LogInformation("Aviso {EventType} sem cobrança; ignorado.", eventType);
                return;
            }

            if (eventType == EVENT_PAYMENT_CREATED)
            {
                await HandleCreatedAsync(gatewayPaymentId, cancellationToken);
                return;
            }

            var result = await _apply.ApplyAsync(gatewayPaymentId, null, cancellationToken);
            if (result.Outcome == PaymentApplyOutcome.NotFound)
                _logger.LogInformation("Aviso {EventType} de cobrança que não é do MonexUp; ignorado.", eventType);
        }

        private async Task HandleCreatedAsync(string gatewayPaymentId, CancellationToken cancellationToken)
        {
            var remote = await _gateway.GetPaymentAsync(gatewayPaymentId, cancellationToken);
            if (remote == null)
                return;

            var ensured = await _apply.EnsureLocalAsync(remote, null, cancellationToken);
            if (ensured == null || !ensured.Created)
                return;

            // Parcela nova de recorrência por PIX/boleto: o pagador recebe o link por email.
            await _notification.NotifyNewInstallmentAsync(ensured.Payment, cancellationToken);
        }

        private static string FallbackEventId(string type, string paymentId, string dateCreated)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{type}|{paymentId}|{dateCreated}"));
            return "h_" + Convert.ToHexString(bytes).Substring(0, 40).ToLowerInvariant();
        }

        private static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value.Substring(0, max));
    }
}
