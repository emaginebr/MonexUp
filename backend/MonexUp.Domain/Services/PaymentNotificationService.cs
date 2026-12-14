using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.MailerSend;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Settings;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class PaymentNotificationService : IPaymentNotificationService
    {
        private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

        private readonly IMailerSendAppService _mailer;
        private readonly PaymentsSettings _payments;
        private readonly MailerSendSettings _mailerSettings;
        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly INetworkDomainFactory _networkFactory;
        private readonly ILogger<PaymentNotificationService> _logger;

        public PaymentNotificationService(
            IMailerSendAppService mailer,
            IOptions<PaymentsSettings> payments,
            IOptions<MailerSendSettings> mailerSettings,
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            INetworkDomainFactory networkFactory,
            ILogger<PaymentNotificationService> logger)
        {
            _mailer = mailer;
            _payments = payments.Value;
            _mailerSettings = mailerSettings.Value;
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _networkFactory = networkFactory;
            _logger = logger;
        }

        public async Task<bool> SendPayLinkAsync(IOrderModel order, CancellationToken cancellationToken = default)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.CustomerEmail))
                return false;

            if (string.IsNullOrWhiteSpace(_payments.PublicBaseUrl))
            {
                _logger.LogWarning("Payments:PublicBaseUrl não configurado: email da cobrança {OrderId} não enviado.", order.OrderId);
                return false;
            }
            if (string.IsNullOrWhiteSpace(_mailerSettings.ApiToken))
            {
                _logger.LogWarning("Token de email não configurado: email da cobrança {OrderId} não enviado.", order.OrderId);
                return false;
            }

            var networkName = _networkFactory.BuildNetworkModel().GetById(order.NetworkId, _networkFactory)?.Name;
            var link = _payments.BuildPayUrl(order.PublicCode);
            var amount = order.Amount.ToString("C", PtBr);
            var recurring = order.Frequency != ChargeFrequencyEnum.OneTime;
            var seller = string.IsNullOrWhiteSpace(networkName) ? "MonexUp" : networkName;

            var subject = recurring
                ? $"Pagamento recorrente de {seller}: {order.Description}"
                : $"Cobrança de {seller}: {order.Description}";
            var html =
                $"<p>Olá, {WebUtility.HtmlEncode(order.CustomerName)}!</p>" +
                $"<p><strong>{WebUtility.HtmlEncode(seller)}</strong> enviou uma cobrança de " +
                $"<strong>{WebUtility.HtmlEncode(amount)}</strong>: {WebUtility.HtmlEncode(order.Description)}.</p>" +
                $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Pagar agora</a></p>" +
                $"<p>Se o botão não funcionar, copie e cole este endereço no navegador:<br>{WebUtility.HtmlEncode(link)}</p>";
            var text =
                $"Olá, {order.CustomerName}!\n\n{seller} enviou uma cobrança de {amount}: {order.Description}.\n\n" +
                $"Pague em: {link}\n";

            try
            {
                var result = await _mailer.SendAsync(new MailerSendEmailInfo
                {
                    To = new List<MailerSendRecipientInfo>
                    {
                        new MailerSendRecipientInfo { Email = order.CustomerEmail, Name = order.CustomerName }
                    },
                    Subject = subject,
                    Html = html,
                    Text = text,
                    Tags = new List<string> { "payment-link" }
                }, cancellationToken);
                return !result.AllSuppressed;
            }
            catch (MailerSendException ex)
            {
                _logger.LogWarning(ex, "Falha ao enviar o email da cobrança {OrderId} (status {Status}).",
                    order.OrderId, (int?)ex.StatusCode);
                return false;
            }
        }

        public async Task NotifyNewInstallmentAsync(IOrderPaymentModel payment, CancellationToken cancellationToken = default)
        {
            if (payment == null
                || payment.Method == PaymentMethodEnum.CreditCard
                || payment.Status != PaymentStatusEnum.Pending)
                return;

            var order = _orderFactory.BuildOrderModel().GetById(payment.OrderId, _orderFactory);
            if (order == null || order.Frequency == ChargeFrequencyEnum.OneTime)
                return;

            // A primeira parcela o pagador acabou de gerar na própria página: só as seguintes viram email.
            var count = _paymentFactory.BuildOrderPaymentModel().ListByOrder(order.OrderId, _paymentFactory).Count;
            if (count <= 1)
                return;

            await SendPayLinkAsync(order, cancellationToken);
        }
    }
}
