using Core.Domain;
using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class PaymentApplyService : IPaymentApplyService
    {
        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly IAsaasAppService _gateway;
        private readonly IBillingFeeService _fees;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<PaymentApplyService> _logger;

        public PaymentApplyService(
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            IAsaasAppService gateway,
            IBillingFeeService fees,
            IUnitOfWork unitOfWork,
            ILogger<PaymentApplyService> logger)
        {
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _gateway = gateway;
            _fees = fees;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        private static DateTime DbNow() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

        public async Task<PaymentApplyResult> ApplyAsync(string gatewayPaymentId, AsaasPaymentInfo known = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(gatewayPaymentId))
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NotFound };

            var remote = known ?? await _gateway.GetPaymentAsync(gatewayPaymentId, cancellationToken);
            var local = _paymentFactory.BuildOrderPaymentModel().GetByGatewayPaymentId(gatewayPaymentId, _paymentFactory);

            if (remote == null || remote.Deleted)
                return local == null
                    ? new PaymentApplyResult { Outcome = PaymentApplyOutcome.NotFound }
                    : CancelLocal(local);

            if (local == null)
            {
                var ensured = await EnsureLocalAsync(remote, null, cancellationToken);
                local = ensured?.Payment;
                if (local == null)
                    return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NotFound };
            }

            var result = Reconcile(local, remote);
            if (result.Outcome == PaymentApplyOutcome.Reversed)
            {
                var order = _orderFactory.BuildOrderModel().GetById(local.OrderId, _orderFactory);
                if (order != null)
                    await CancelSubscriptionAfterReversalAsync(order, cancellationToken);
            }
            return result;
        }

        private PaymentApplyResult Reconcile(IOrderPaymentModel local, AsaasPaymentInfo remote)
        {
            var order = _orderFactory.BuildOrderModel().GetById(local.OrderId, _orderFactory);
            if (order == null)
            {
                _logger.LogWarning("Parcela {PaymentId} sem cobrança correspondente.", local.PaymentId);
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };
            }

            if (AsaasPaymentStatus.IsPaid(remote.Status))
                return ApplyPaid(order, local, remote);
            if (AsaasPaymentStatus.IsReversed(remote.Status))
                return ApplyReversal(order, local, remote);
            if (remote.Status == AsaasPaymentStatus.OVERDUE)
                return ApplyOverdue(order, local);

            return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };
        }

        // ---------- Pagamento ----------

        private PaymentApplyResult ApplyPaid(IOrderModel order, IOrderPaymentModel local, AsaasPaymentInfo remote)
        {
            if (local.AppliedAt.HasValue)
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };

            if (remote.Value != local.Amount)
            {
                // Valor diferente do cobrado: não gera comissão, fica para revisão.
                _logger.LogWarning("Pagamento da parcela {PaymentId} com valor divergente do cobrado; cobrança {OrderId} em revisão.",
                    local.PaymentId, order.OrderId);
                _unitOfWork.ExecuteInTransaction(() =>
                {
                    local.Status = PaymentStatusEnum.UnderReview;
                    local.PaidAmount = remote.Value;
                    local.Update(_paymentFactory);
                    order.Status = OrderStatusEnum.UnderReview;
                    order.Update(_orderFactory);
                });
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.UnderReview, Payment = local };
            }

            var applied = false;
            _unitOfWork.ExecuteInTransaction(() =>
            {
                applied = false;
                var now = DbNow();
                if (!_paymentFactory.BuildOrderPaymentModel().TryMarkApplied(local.PaymentId, now, _paymentFactory))
                    return;

                local.Status = PaymentStatusEnum.Paid;
                local.PaidAmount = remote.Value;
                local.PaidAt = now;
                ApplyCard(remote, c => { local.CardBrand = c.brand; local.CardLast4 = c.last4; });
                local.Update(_paymentFactory);

                order.Status = order.Frequency == ChargeFrequencyEnum.OneTime ? OrderStatusEnum.Paid : OrderStatusEnum.Active;
                order.PaymentMethod ??= local.Method;
                if (local.Method == PaymentMethodEnum.CreditCard)
                    ApplyCard(remote, c => { order.CardBrand = c.brand; order.CardLast4 = c.last4; });
                order.Update(_orderFactory);

                _fees.RecordFeesForPayment(local.PaymentId);
                applied = true;
            });

            return new PaymentApplyResult
            {
                Outcome = applied ? PaymentApplyOutcome.Applied : PaymentApplyOutcome.NoChange,
                Payment = local
            };
        }

        private static void ApplyCard(AsaasPaymentInfo remote, Action<(string brand, string last4)> set)
        {
            var card = remote.CreditCard;
            if (card == null)
                return;
            var number = new string((card.CreditCardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (number.Length < 4 && string.IsNullOrWhiteSpace(card.CreditCardBrand))
                return;
            set((Truncate(card.CreditCardBrand, 20),
                number.Length >= 4 ? number.Substring(number.Length - 4) : null));
        }

        private static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value.Substring(0, max));

        // ---------- Estorno / chargeback ----------

        private PaymentApplyResult ApplyReversal(IOrderModel order, IOrderPaymentModel local, AsaasPaymentInfo remote)
        {
            if (local.ReversedAt.HasValue)
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };

            var wasApplied = local.AppliedAt.HasValue;
            var original = local.PaidAmount ?? local.Amount;

            _unitOfWork.ExecuteInTransaction(() =>
            {
                var now = DbNow();
                local.Status = PaymentStatusEnum.Refunded;
                local.ReversedAt = now;
                local.Update(_paymentFactory);

                order.Status = OrderStatusEnum.Refunded;
                if (order.Frequency != ChargeFrequencyEnum.OneTime)
                    order.CanceledAt = now;
                order.Update(_orderFactory);

                if (wasApplied)
                    _fees.ReversePayment(local.PaymentId, remote.Value, original);
            });

            _logger.LogInformation("Parcela {PaymentId} estornada; cobrança {OrderId} marcada como estornada.", local.PaymentId, order.OrderId);
            return new PaymentApplyResult { Outcome = PaymentApplyOutcome.Reversed, Payment = local };
        }

        /// <summary>Estorno de parcela recorrente encerra a assinatura no provedor (melhor esforço; a conciliação repete).</summary>
        private async Task CancelSubscriptionAfterReversalAsync(IOrderModel order, CancellationToken cancellationToken)
        {
            if (order.Frequency == ChargeFrequencyEnum.OneTime || string.IsNullOrWhiteSpace(order.GatewaySubscriptionId))
                return;
            try
            {
                await _gateway.DeleteSubscriptionAsync(order.GatewaySubscriptionId, cancellationToken);
            }
            catch (AsaasException ex)
            {
                _logger.LogWarning(ex, "Não foi possível encerrar a assinatura da cobrança {OrderId} após o estorno (status {Status}).",
                    order.OrderId, (int?)ex.StatusCode);
            }
        }

        // ---------- Vencida / removida ----------

        private PaymentApplyResult ApplyOverdue(IOrderModel order, IOrderPaymentModel local)
        {
            if (local.Status != PaymentStatusEnum.Pending)
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };

            _unitOfWork.ExecuteInTransaction(() =>
            {
                local.Status = PaymentStatusEnum.Overdue;
                local.Update(_paymentFactory);
                if (order.Status == OrderStatusEnum.Pending || order.Status == OrderStatusEnum.Active)
                {
                    order.Status = OrderStatusEnum.Overdue;
                    order.Update(_orderFactory);
                }
            });
            return new PaymentApplyResult { Outcome = PaymentApplyOutcome.Overdue, Payment = local };
        }

        private PaymentApplyResult CancelLocal(IOrderPaymentModel local)
        {
            if (local.Status != PaymentStatusEnum.Pending && local.Status != PaymentStatusEnum.Overdue)
                return new PaymentApplyResult { Outcome = PaymentApplyOutcome.NoChange, Payment = local };

            local.Status = PaymentStatusEnum.Canceled;
            local.Update(_paymentFactory);
            return new PaymentApplyResult { Outcome = PaymentApplyOutcome.Canceled, Payment = local };
        }

        // ---------- Linha local ----------

        public async Task<EnsureLocalResult> EnsureLocalAsync(AsaasPaymentInfo remote, IOrderModel order = null, CancellationToken cancellationToken = default)
        {
            if (remote == null || string.IsNullOrWhiteSpace(remote.Id))
                return null;

            var existing = _paymentFactory.BuildOrderPaymentModel().GetByGatewayPaymentId(remote.Id, _paymentFactory);
            if (existing != null)
                return new EnsureLocalResult { Payment = existing, Created = false };

            order ??= FindOrder(remote);
            if (order == null)
                return null;

            if (!TryMapMethod(remote.BillingType, out var method))
            {
                _logger.LogWarning("Parcela da cobrança {OrderId} com forma de pagamento não suportada; ignorada.", order.OrderId);
                return null;
            }

            var model = _paymentFactory.BuildOrderPaymentModel();
            model.OrderId = order.OrderId;
            model.GatewayPaymentId = remote.Id;
            model.Method = method;
            model.Amount = remote.Value;
            model.DueDate = ParseDate(remote.DueDate) ?? BusinessClock.Today();
            model.Status = remote.Status == AsaasPaymentStatus.OVERDUE ? PaymentStatusEnum.Overdue : PaymentStatusEnum.Pending;
            ApplyCard(remote, c => { model.CardBrand = c.brand; model.CardLast4 = c.last4; });

            if (!AsaasPaymentStatus.IsPaid(remote.Status) && !AsaasPaymentStatus.IsReversed(remote.Status))
                await FillCheckoutDataAsync(model, remote, cancellationToken);

            try
            {
                model.Insert(_paymentFactory);
            }
            catch (Exception ex)
            {
                // Corrida com o aviso do provedor (índice único): usa a linha que já existe.
                _logger.LogWarning(ex, "Falha ao gravar a parcela da cobrança {OrderId}; relendo a existente.", order.OrderId);
                var raced = _paymentFactory.BuildOrderPaymentModel().GetByGatewayPaymentId(remote.Id, _paymentFactory);
                if (raced == null)
                    throw;
                return new EnsureLocalResult { Payment = raced, Created = false };
            }
            return new EnsureLocalResult { Payment = model, Created = true };
        }

        /// <summary>Copia-e-cola do PIX e linha digitável do boleto, para a página pública. Melhor esforço.</summary>
        private async Task FillCheckoutDataAsync(IOrderPaymentModel model, AsaasPaymentInfo remote, CancellationToken cancellationToken)
        {
            try
            {
                if (model.Method == PaymentMethodEnum.Pix)
                {
                    var qr = await _gateway.GetPixQrCodeAsync(remote.Id, cancellationToken);
                    model.PixCopyPaste = qr?.Payload;
                    model.PixExpiresAt = ParseDateTime(qr?.ExpirationDate);
                }
                else if (model.Method == PaymentMethodEnum.Boleto)
                {
                    var boleto = await _gateway.GetBoletoAsync(remote.Id, cancellationToken);
                    model.BoletoLine = boleto?.IdentificationField;
                }
            }
            catch (AsaasException ex)
            {
                _logger.LogWarning(ex, "Não foi possível obter os dados de pagamento da parcela (status {Status}); a página os buscará.",
                    (int?)ex.StatusCode);
            }
        }

        private IOrderModel FindOrder(AsaasPaymentInfo remote)
        {
            if (!string.IsNullOrWhiteSpace(remote.Subscription))
                return _orderFactory.BuildOrderModel().GetByGatewaySubscriptionId(remote.Subscription, _orderFactory);

            if (long.TryParse(remote.ExternalReference, NumberStyles.None, CultureInfo.InvariantCulture, out var orderId) && orderId > 0)
            {
                var order = _orderFactory.BuildOrderModel().GetById(orderId, _orderFactory);
                // O cliente do provedor tem que ser o da cobrança (referência externa não é prova).
                if (order != null && (string.IsNullOrWhiteSpace(order.GatewayCustomerId)
                                      || string.Equals(order.GatewayCustomerId, remote.Customer, StringComparison.Ordinal)))
                    return order;
            }
            return null;
        }

        public static bool TryMapMethod(string billingType, out PaymentMethodEnum method)
        {
            switch (billingType)
            {
                case AsaasBillingType.PIX: method = PaymentMethodEnum.Pix; return true;
                case AsaasBillingType.BOLETO: method = PaymentMethodEnum.Boleto; return true;
                case AsaasBillingType.CREDIT_CARD: method = PaymentMethodEnum.CreditCard; return true;
                default: method = default; return false;
            }
        }

        public static DateTime? ParseDate(string value) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? DateTime.SpecifyKind(d.Date, DateTimeKind.Unspecified)
                : (DateTime?)null;

        public static DateTime? ParseDateTime(string value) =>
            DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
                ? DateTime.SpecifyKind(d, DateTimeKind.Unspecified)
                : (DateTime?)null;
    }
}
