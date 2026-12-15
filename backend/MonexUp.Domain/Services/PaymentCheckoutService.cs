using Microsoft.Extensions.Logging;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    /// <summary>
    /// Página pública de pagamento: PIX, boleto e cartão no próprio site. O cartão só passa pela memória do pedido
    /// ao provedor; no banco ficam apenas bandeira e final.
    /// </summary>
    public class PaymentCheckoutService : IPaymentCheckoutService
    {
        private const int PIX_DUE_DAYS = 1;
        private const int BOLETO_DUE_DAYS = 3;

        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly INetworkDomainFactory _networkFactory;
        private readonly IProductService _products;
        private readonly IUserService _userService;
        private readonly IAsaasAppService _gateway;
        private readonly IPaymentCustomerService _customers;
        private readonly IPaymentApplyService _apply;
        private readonly ILogger<PaymentCheckoutService> _logger;

        public PaymentCheckoutService(
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            INetworkDomainFactory networkFactory,
            IProductService products,
            IUserService userService,
            IAsaasAppService gateway,
            IPaymentCustomerService customers,
            IPaymentApplyService apply,
            ILogger<PaymentCheckoutService> logger)
        {
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _networkFactory = networkFactory;
            _products = products;
            _userService = userService;
            _gateway = gateway;
            _customers = customers;
            _apply = apply;
            _logger = logger;
        }

        // ---------- Leitura ----------

        public async Task<PublicChargeInfo> GetAsync(string publicCode, CancellationToken cancellationToken = default)
        {
            var order = LoadByCode(publicCode);
            var payments = ListPayments(order);
            var enabled = _gateway.IsEnabled;
            var open = FindOpen(payments);
            var hasPaid = payments.Any(x => x.AppliedAt != null);
            var recurring = order.Frequency != ChargeFrequencyEnum.OneTime;

            var sellerName = order.SellerId.HasValue ? (await _userService.GetByIdAsync(order.SellerId.Value))?.Name : null;
            var networkName = _networkFactory.BuildNetworkModel().GetById(order.NetworkId, _networkFactory)?.Name;

            var info = new PublicChargeInfo
            {
                NetworkName = networkName,
                SellerName = sellerName,
                Description = order.Description,
                Amount = order.Amount,
                Frequency = order.Frequency,
                CustomerName = order.CustomerName,
                Status = order.Status.ToWire(),
                PaymentsEnabled = enabled
            };

            // Cobranças anteriores ao catálogo (sem produto) ficam com os campos do produto nulos.
            if (order.ProductId.HasValue)
            {
                info.ProductName = order.ProductName;
                info.ProductAmount = order.Amount - order.DeliveryAmount;
                info.DeliveryAmount = order.DeliveryAmount;
                info.IsDonation = order.IsDonation;
                var presentation = await _products.GetPresentationAsync(order.ProductId.Value, cancellationToken);
                info.ProductDescription = presentation?.Description;
                info.ProductImageUrl = presentation?.MainImageUrl;
            }

            if (enabled && IsPayable(order))
            {
                info.AllowedMethods = new List<string>
                {
                    PaymentMethodEnum.Pix.ToWire(), PaymentMethodEnum.Boleto.ToWire(), PaymentMethodEnum.CreditCard.ToWire()
                };
                if (recurring && hasPaid && order.PaymentMethod.HasValue)
                    info.LockedMethod = order.PaymentMethod.Value.ToWire();
            }

            if (recurring)
                info.NextDueDate = PaymentMapper.NextDueDate(order, payments);

            if (recurring && order.PaymentMethod == PaymentMethodEnum.CreditCard && !string.IsNullOrEmpty(order.CardLast4))
                info.Card = new CardDisplayInfo { Brand = order.CardBrand, Last4 = order.CardLast4 };

            var shown = open ?? LastSettled(payments);
            if (shown != null)
                info.Current = await BuildCurrentAsync(order, shown, includeProviderData: open != null && enabled, cancellationToken);

            return info;
        }

        public PaymentStatusInfo GetStatus(string publicCode)
        {
            var order = LoadByCode(publicCode);
            var payments = ListPayments(order);
            var shown = FindOpen(payments) ?? LastSettled(payments);
            return new PaymentStatusInfo
            {
                Status = order.Status.ToWire(),
                Current = shown == null
                    ? null
                    : new PaymentStatusCurrentInfo
                    {
                        PaymentId = shown.PaymentId,
                        Status = shown.Status.ToWire(),
                        Method = shown.Method.ToWire()
                    }
            };
        }

        public async Task<AsaasFileResult> GetBoletoPdfAsync(string publicCode, long paymentId, CancellationToken cancellationToken = default)
        {
            var order = LoadByCode(publicCode);
            var payment = _paymentFactory.BuildOrderPaymentModel().GetById(paymentId, _paymentFactory);
            if (payment == null || payment.OrderId != order.OrderId
                || payment.Method != PaymentMethodEnum.Boleto || payment.Status == PaymentStatusEnum.Canceled)
                throw PaymentFlowException.NotFound();
            if (!_gateway.IsEnabled)
                throw PaymentFlowException.Unavailable();

            try
            {
                return await _gateway.GetBoletoPdfAsync(payment.GatewayPaymentId, cancellationToken);
            }
            catch (AsaasException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                throw PaymentFlowException.NotFound();
            }
            catch (AsaasException ex)
            {
                throw MapProviderError(ex, "boleto", order.OrderId);
            }
        }

        // ---------- Checkout ----------

        public async Task<PaymentCheckoutInfo> CheckoutAsync(string publicCode, PaymentCheckoutRequest request, string remoteIp, CancellationToken cancellationToken = default)
        {
            if (request == null || !PaymentWire.TryParseMethod(request.Method, out var method))
                throw PaymentFlowException.InvalidRequest();
            if (method == PaymentMethodEnum.CreditCard && (request.CreditCard == null || request.Holder == null))
                throw PaymentFlowException.InvalidRequest();

            var order = LoadByCode(publicCode);
            if (!_gateway.IsEnabled)
                throw PaymentFlowException.Unavailable();
            EnsurePayable(order);

            var payments = ListPayments(order);
            var recurring = order.Frequency != ChargeFrequencyEnum.OneTime;

            if (recurring)
                return await CheckoutRecurringAsync(order, payments, method, request, remoteIp, cancellationToken);
            return await CheckoutOneTimeAsync(order, payments, method, request, remoteIp, cancellationToken);
        }

        private async Task<PaymentCheckoutInfo> CheckoutOneTimeAsync(
            IOrderModel order, IList<IOrderPaymentModel> payments, PaymentMethodEnum method,
            PaymentCheckoutRequest request, string remoteIp, CancellationToken cancellationToken)
        {
            var open = FindOpen(payments);
            if (open != null && open.Method == method && method != PaymentMethodEnum.CreditCard)
                return await ToCheckoutInfoAsync(order, open, cancellationToken);

            var customerId = await EnsureCustomerAsync(order, cancellationToken);
            var today = BusinessClock.Today();

            AsaasPaymentInfo remote;
            try
            {
                var create = new AsaasPaymentRequest
                {
                    Customer = customerId,
                    BillingType = ToBillingType(method),
                    Value = order.Amount,
                    DueDate = FormatDate(today.AddDays(method == PaymentMethodEnum.Boleto ? BOLETO_DUE_DAYS : PIX_DUE_DAYS)),
                    Description = order.Description,
                    ExternalReference = order.OrderId.ToString(CultureInfo.InvariantCulture)
                };
                if (method == PaymentMethodEnum.CreditCard)
                {
                    create.DueDate = FormatDate(today);
                    create.CreditCard = ToProviderCard(request.CreditCard);
                    create.CreditCardHolderInfo = ToProviderHolder(request.Holder);
                    create.RemoteIp = remoteIp;
                }
                remote = await _gateway.CreatePaymentAsync(create, cancellationToken);
            }
            catch (AsaasException ex)
            {
                throw method == PaymentMethodEnum.CreditCard ? MapCardError(ex, order.OrderId) : MapProviderError(ex, "checkout", order.OrderId);
            }

            // Só depois da nova cobrança existir a anterior (de outro método) sai do ar.
            if (open != null)
                await CancelOpenAsync(open, cancellationToken);

            order.PaymentMethod = method;
            order.Update(_orderFactory);

            var ensured = await _apply.EnsureLocalAsync(remote, order, cancellationToken);
            var local = ensured?.Payment ?? throw PaymentFlowException.ProviderError();

            if (method == PaymentMethodEnum.CreditCard)
                await ApplyKnownAsync(local, remote, cancellationToken);

            return await ToCheckoutInfoAsync(order, ReloadPayment(local), cancellationToken);
        }

        private async Task<PaymentCheckoutInfo> CheckoutRecurringAsync(
            IOrderModel order, IList<IOrderPaymentModel> payments, PaymentMethodEnum method,
            PaymentCheckoutRequest request, string remoteIp, CancellationToken cancellationToken)
        {
            var hasPaid = payments.Any(x => x.AppliedAt != null);
            var open = FindOpen(payments);

            if (hasPaid)
            {
                if (order.PaymentMethod.HasValue && order.PaymentMethod.Value != method)
                    throw PaymentFlowException.MethodLocked();
                if (open == null)
                    throw PaymentFlowException.AlreadyPaid();
                return await ToCheckoutInfoAsync(order, open, cancellationToken);
            }

            var hasSubscription = !string.IsNullOrWhiteSpace(order.GatewaySubscriptionId);
            if (hasSubscription && order.PaymentMethod == method && method != PaymentMethodEnum.CreditCard)
            {
                // Mesmo método escolhido de novo, antes do 1º pagamento: a recorrência já existe.
                if (open == null)
                {
                    await SyncSubscriptionPaymentsAsync(order, cancellationToken);
                    open = FindOpen(ListPayments(order));
                }
                if (open != null)
                    return await ToCheckoutInfoAsync(order, open, cancellationToken);
            }

            var customerId = await EnsureCustomerAsync(order, cancellationToken);
            var today = BusinessClock.Today();
            var nextDue = order.StartDate.Date > today ? order.StartDate.Date : today;

            AsaasSubscriptionInfo subscription;
            try
            {
                var create = new AsaasSubscriptionRequest
                {
                    Customer = customerId,
                    BillingType = ToBillingType(method),
                    Value = order.Amount,
                    NextDueDate = FormatDate(nextDue),
                    Cycle = ToCycle(order.Frequency),
                    Description = order.Description,
                    ExternalReference = order.OrderId.ToString(CultureInfo.InvariantCulture)
                };
                if (method == PaymentMethodEnum.CreditCard)
                {
                    create.CreditCard = ToProviderCard(request.CreditCard);
                    create.CreditCardHolderInfo = ToProviderHolder(request.Holder);
                    create.RemoteIp = remoteIp;
                }
                subscription = await _gateway.CreateSubscriptionAsync(create, cancellationToken);
            }
            catch (AsaasException ex)
            {
                throw method == PaymentMethodEnum.CreditCard ? MapCardError(ex, order.OrderId) : MapProviderError(ex, "subscription", order.OrderId);
            }

            // Recorrência nova no ar: a anterior (método trocado antes do 1º pagamento) é encerrada.
            if (hasSubscription)
            {
                try
                {
                    await _gateway.DeleteSubscriptionAsync(order.GatewaySubscriptionId, cancellationToken);
                }
                catch (AsaasException ex)
                {
                    _logger.LogWarning(ex, "Não foi possível encerrar a recorrência anterior da cobrança {OrderId} (status {Status}).",
                        order.OrderId, (int?)ex.StatusCode);
                }
                foreach (var stale in payments.Where(x => x.AppliedAt == null
                    && (x.Status == PaymentStatusEnum.Pending || x.Status == PaymentStatusEnum.Overdue)))
                {
                    stale.Status = PaymentStatusEnum.Canceled;
                    stale.Update(_paymentFactory);
                }
            }

            order.GatewaySubscriptionId = subscription.Id;
            order.PaymentMethod = method;
            if (method == PaymentMethodEnum.CreditCard)
            {
                var card = subscription.CreditCard;
                var digits = new string((card?.CreditCardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
                order.CardBrand = Truncate(card?.CreditCardBrand, 20);
                order.CardLast4 = digits.Length >= 4 ? digits.Substring(digits.Length - 4) : null;
            }
            else
            {
                order.CardBrand = null;
                order.CardLast4 = null;
            }
            order.Update(_orderFactory);

            await SyncSubscriptionPaymentsAsync(order, cancellationToken);

            var current = FindOpen(ListPayments(order)) ?? LastSettled(ListPayments(order));
            if (current == null)
                return new PaymentCheckoutInfo { Status = order.Status.ToWire(), Current = null };
            return await ToCheckoutInfoAsync(order, current, cancellationToken);
        }

        /// <summary>Traz as parcelas da recorrência para o banco (e aplica as que já vieram pagas).</summary>
        private async Task SyncSubscriptionPaymentsAsync(IOrderModel order, CancellationToken cancellationToken)
        {
            AsaasListResponse<AsaasPaymentInfo> list;
            try
            {
                list = await _gateway.ListSubscriptionPaymentsAsync(order.GatewaySubscriptionId, 0, 50, cancellationToken);
            }
            catch (AsaasException ex)
            {
                throw MapProviderError(ex, "subscription-payments", order.OrderId);
            }

            foreach (var remote in list?.Data ?? new List<AsaasPaymentInfo>())
            {
                var ensured = await _apply.EnsureLocalAsync(remote, order, cancellationToken);
                if (ensured?.Payment != null)
                    await ApplyKnownAsync(ensured.Payment, remote, cancellationToken);
            }
        }

        private async Task ApplyKnownAsync(IOrderPaymentModel local, AsaasPaymentInfo remote, CancellationToken cancellationToken)
        {
            if (!AsaasPaymentStatus.IsPaid(remote.Status) && !AsaasPaymentStatus.IsReversed(remote.Status))
                return;
            try
            {
                await _apply.ApplyAsync(remote.Id, remote, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A cobrança já foi feita no provedor: o aviso/conciliação aplica de novo (idempotente).
                _logger.LogError(ex, "Falha ao aplicar o pagamento da parcela {PaymentId}; a conciliação refaz.", local.PaymentId);
            }
        }

        // ---------- Troca de cartão ----------

        public async Task<CardDisplayInfo> ChangeCardAsync(string publicCode, ChangeCardRequest request, string remoteIp, CancellationToken cancellationToken = default)
        {
            if (request?.CreditCard == null || request.Holder == null)
                throw PaymentFlowException.InvalidRequest();

            var order = LoadByCode(publicCode);
            if (!_gateway.IsEnabled)
                throw PaymentFlowException.Unavailable();
            if (order.Frequency == ChargeFrequencyEnum.OneTime
                || order.PaymentMethod != PaymentMethodEnum.CreditCard
                || string.IsNullOrWhiteSpace(order.GatewaySubscriptionId)
                || order.Status == OrderStatusEnum.Canceled || order.Status == OrderStatusEnum.Refunded)
                throw PaymentFlowException.InvalidRequest();

            AsaasSubscriptionInfo updated;
            try
            {
                updated = await _gateway.UpdateSubscriptionCreditCardAsync(order.GatewaySubscriptionId, new AsaasSubscriptionCreditCardRequest
                {
                    CreditCard = ToProviderCard(request.CreditCard),
                    CreditCardHolderInfo = ToProviderHolder(request.Holder),
                    RemoteIp = remoteIp
                }, cancellationToken);
            }
            catch (AsaasException ex)
            {
                throw MapCardError(ex, order.OrderId);
            }

            var digits = new string((updated?.CreditCard?.CreditCardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            order.CardBrand = Truncate(updated?.CreditCard?.CreditCardBrand, 20) ?? order.CardBrand;
            order.CardLast4 = digits.Length >= 4 ? digits.Substring(digits.Length - 4) : order.CardLast4;
            order.Update(_orderFactory);
            return new CardDisplayInfo { Brand = order.CardBrand, Last4 = order.CardLast4 };
        }

        // ---------- Montagem da resposta ----------

        private async Task<PaymentCheckoutInfo> ToCheckoutInfoAsync(IOrderModel order, IOrderPaymentModel payment, CancellationToken cancellationToken)
        {
            return new PaymentCheckoutInfo
            {
                Status = payment.Status == PaymentStatusEnum.Paid ? "paid" : "pending",
                Current = await BuildCurrentAsync(order, payment, includeProviderData: payment.Status != PaymentStatusEnum.Paid, cancellationToken)
            };
        }

        private async Task<CurrentPaymentInfo> BuildCurrentAsync(IOrderModel order, IOrderPaymentModel payment, bool includeProviderData, CancellationToken cancellationToken)
        {
            var current = new CurrentPaymentInfo
            {
                PaymentId = payment.PaymentId,
                Method = payment.Method.ToWire(),
                Status = payment.Status.ToWire(),
                Amount = payment.Amount,
                DueDate = payment.DueDate
            };

            if (payment.Status != PaymentStatusEnum.Pending && payment.Status != PaymentStatusEnum.Overdue)
                return current;

            if (payment.Method == PaymentMethodEnum.Pix)
            {
                var pix = new PixCheckoutInfo { CopyPaste = payment.PixCopyPaste, ExpiresAt = payment.PixExpiresAt };
                if (includeProviderData)
                {
                    try
                    {
                        var qr = await _gateway.GetPixQrCodeAsync(payment.GatewayPaymentId, cancellationToken);
                        if (qr != null)
                        {
                            pix.CopyPaste = qr.Payload ?? pix.CopyPaste;
                            pix.QrCodeImage = string.IsNullOrWhiteSpace(qr.EncodedImage)
                                ? null
                                : (qr.EncodedImage.StartsWith("data:", StringComparison.Ordinal) ? qr.EncodedImage : "data:image/png;base64," + qr.EncodedImage);
                            pix.ExpiresAt = PaymentApplyService.ParseDateTime(qr.ExpirationDate) ?? pix.ExpiresAt;
                        }
                    }
                    catch (AsaasException ex)
                    {
                        // A tela ainda mostra o copia-e-cola guardado; sem ele, o pagador tenta de novo.
                        _logger.LogWarning(ex, "Não foi possível obter o QR Code da parcela {PaymentId} (status {Status}).",
                            payment.PaymentId, (int?)ex.StatusCode);
                    }
                }
                current.Pix = pix;
            }
            else if (payment.Method == PaymentMethodEnum.Boleto)
            {
                current.Boleto = new BoletoCheckoutInfo
                {
                    Line = payment.BoletoLine,
                    PdfUrl = $"/api/pay/{Uri.EscapeDataString(order.PublicCode)}/boleto/{payment.PaymentId}.pdf"
                };
            }
            return current;
        }

        // ---------- Auxiliares ----------

        private IOrderModel LoadByCode(string publicCode)
        {
            if (string.IsNullOrWhiteSpace(publicCode) || publicCode.Length > 64)
                throw PaymentFlowException.NotFound();
            return _orderFactory.BuildOrderModel().GetByPublicCode(publicCode.Trim(), _orderFactory)
                ?? throw PaymentFlowException.NotFound();
        }

        private IList<IOrderPaymentModel> ListPayments(IOrderModel order) =>
            _paymentFactory.BuildOrderPaymentModel().ListByOrder(order.OrderId, _paymentFactory).ToList();

        private static IOrderPaymentModel FindOpen(IEnumerable<IOrderPaymentModel> payments) =>
            payments
                .Where(x => x.AppliedAt == null && (x.Status == PaymentStatusEnum.Pending || x.Status == PaymentStatusEnum.Overdue))
                .OrderByDescending(x => x.PaymentId)
                .FirstOrDefault();

        private static IOrderPaymentModel LastSettled(IEnumerable<IOrderPaymentModel> payments) =>
            payments
                .Where(x => x.Status == PaymentStatusEnum.Paid || x.Status == PaymentStatusEnum.Refunded)
                .OrderByDescending(x => x.PaymentId)
                .FirstOrDefault();

        private IOrderPaymentModel ReloadPayment(IOrderPaymentModel payment) =>
            _paymentFactory.BuildOrderPaymentModel().GetById(payment.PaymentId, _paymentFactory) ?? payment;

        private static bool IsPayable(IOrderModel order) =>
            order.Status == OrderStatusEnum.Pending || order.Status == OrderStatusEnum.Active || order.Status == OrderStatusEnum.Overdue;

        private static void EnsurePayable(IOrderModel order)
        {
            if (order.Status == OrderStatusEnum.Paid || order.Status == OrderStatusEnum.Refunded)
                throw PaymentFlowException.AlreadyPaid();
            if (!IsPayable(order))
                throw PaymentFlowException.InvalidRequest();
        }

        private async Task CancelOpenAsync(IOrderPaymentModel open, CancellationToken cancellationToken)
        {
            try
            {
                await _gateway.CancelPaymentAsync(open.GatewayPaymentId, cancellationToken);
                open.Status = PaymentStatusEnum.Canceled;
                open.Update(_paymentFactory);
            }
            catch (AsaasException ex)
            {
                _logger.LogWarning(ex, "Não foi possível cancelar a parcela {PaymentId} anterior (status {Status}).",
                    open.PaymentId, (int?)ex.StatusCode);
            }
        }

        private async Task<string> EnsureCustomerAsync(IOrderModel order, CancellationToken cancellationToken)
        {
            try
            {
                var id = await _customers.EnsureAsync(new PaymentCustomerRequest
                {
                    Document = order.CustomerDocument,
                    Name = order.CustomerName,
                    Email = order.CustomerEmail,
                    Phone = order.CustomerPhone
                }, false, cancellationToken);
                if (!string.Equals(order.GatewayCustomerId, id, StringComparison.Ordinal))
                {
                    order.GatewayCustomerId = id;
                    order.Update(_orderFactory);
                }
                return id;
            }
            catch (AsaasException ex)
            {
                throw MapProviderError(ex, "customer", order.OrderId);
            }
        }

        private PaymentFlowException MapProviderError(AsaasException ex, string step, long orderId)
        {
            if (ex.IsMisconfigured)
            {
                _logger.LogError("Pagamentos: chave recusada pelo provedor (etapa {Step}, cobrança {OrderId}, status {Status}).",
                    step, orderId, (int?)ex.StatusCode);
                return PaymentFlowException.Unavailable();
            }
            _logger.LogError(ex, "Pagamentos: falha no provedor (etapa {Step}, cobrança {OrderId}, status {Status}, códigos {Codes}).",
                step, orderId, (int?)ex.StatusCode, string.Join(",", ex.ErrorCodes));
            return PaymentFlowException.ProviderError(ex);
        }

        /// <summary>Recusa do cartão (400 do provedor) vira mensagem fixa; o motivo do provedor nunca sai.</summary>
        private PaymentFlowException MapCardError(AsaasException ex, long orderId)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                _logger.LogInformation("Cartão recusado na cobrança {OrderId} (códigos {Codes}).", orderId, string.Join(",", ex.ErrorCodes));
                return PaymentFlowException.CardRefused();
            }
            return MapProviderError(ex, "card", orderId);
        }

        private static string ToBillingType(PaymentMethodEnum method) => method switch
        {
            PaymentMethodEnum.Pix => AsaasBillingType.PIX,
            PaymentMethodEnum.Boleto => AsaasBillingType.BOLETO,
            _ => AsaasBillingType.CREDIT_CARD
        };

        private static string ToCycle(ChargeFrequencyEnum frequency) => frequency switch
        {
            ChargeFrequencyEnum.Monthly => AsaasCycle.MONTHLY,
            ChargeFrequencyEnum.Bimonthly => AsaasCycle.BIMONTHLY,
            ChargeFrequencyEnum.Quarterly => AsaasCycle.QUARTERLY,
            ChargeFrequencyEnum.Semiannual => AsaasCycle.SEMIANNUALLY,
            ChargeFrequencyEnum.Annual => AsaasCycle.YEARLY,
            _ => throw PaymentFlowException.InvalidRequest()
        };

        private static string FormatDate(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static AsaasCreditCardInfo ToProviderCard(CheckoutCardInfo card) => new AsaasCreditCardInfo
        {
            HolderName = card.HolderName?.Trim() ?? string.Empty,
            Number = OnlyDigits(card.Number),
            ExpiryMonth = (card.ExpiryMonth ?? string.Empty).Trim().PadLeft(2, '0'),
            ExpiryYear = (card.ExpiryYear ?? string.Empty).Trim(),
            Ccv = card.Ccv?.Trim() ?? string.Empty
        };

        private static AsaasCreditCardHolderInfo ToProviderHolder(CheckoutHolderInfo holder) => new AsaasCreditCardHolderInfo
        {
            Name = holder.Name?.Trim() ?? string.Empty,
            Email = holder.Email?.Trim() ?? string.Empty,
            CpfCnpj = OnlyDigits(holder.Document),
            PostalCode = OnlyDigits(holder.PostalCode),
            AddressNumber = holder.AddressNumber?.Trim() ?? string.Empty,
            MobilePhone = OnlyDigits(holder.Phone)
        };

        private static string OnlyDigits(string value) => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        private static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value.Substring(0, max));
    }
}
