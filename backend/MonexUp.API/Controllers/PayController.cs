using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonexUp.API.Extensions;
using MonexUp.Application;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Payment;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    /// <summary>
    /// Página pública de pagamento: anônima, identificada só pelo código da cobrança, com limite por IP.
    /// Sem <c>[ApiController]</c> de propósito: erro de binding de corpo com cartão/CPF não pode ecoar o que foi enviado.
    /// </summary>
    [Route("pay")]
    [AllowAnonymous]
    [EnableRateLimiting(Initializer.PAY_RATE_LIMIT_POLICY)]
    [PaymentErrors]
    public class PayController : ControllerBase
    {
        private readonly IPaymentCheckoutService _checkoutService;
        private readonly IValidator<PaymentCheckoutRequest> _checkoutValidator;
        private readonly IValidator<ChangeCardRequest> _changeCardValidator;
        private readonly Initializer.ICardAttemptLimiter _cardLimiter;

        public PayController(
            IPaymentCheckoutService checkoutService,
            IValidator<PaymentCheckoutRequest> checkoutValidator,
            IValidator<ChangeCardRequest> changeCardValidator,
            Initializer.ICardAttemptLimiter cardLimiter)
        {
            _checkoutService = checkoutService;
            _checkoutValidator = checkoutValidator;
            _changeCardValidator = changeCardValidator;
            _cardLimiter = cardLimiter;
        }

        /// <summary>Dados da cobrança para a página de pagamento. Sem chave de pagamentos, <c>paymentsEnabled = false</c>.</summary>
        [HttpGet("{code}")]
        [ProducesResponseType(typeof(PublicChargeInfo), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(string code, CancellationToken ct)
        {
            Response.Headers["Cache-Control"] = "no-store";
            return Ok(await _checkoutService.GetAsync(code, ct));
        }

        /// <summary>Escolhe a forma de pagamento (PIX, boleto ou cartão) e gera/cobra a parcela.</summary>
        [SensitivePayload]
        [HttpPost("{code}/checkout")]
        [ProducesResponseType(typeof(PaymentCheckoutInfo), StatusCodes.Status200OK)]
        public async Task<IActionResult> Checkout(string code, [FromBody] PaymentCheckoutRequest request, CancellationToken ct)
        {
            if (request == null)
                throw PaymentFlowException.InvalidRequest();
            await _checkoutValidator.ValidateAndThrowMonexUpAsync(request);

            // PIX e boleto compartilham a rota com o cartão; só o cartão gasta a cota de tentativas.
            if (PaymentWire.TryParseMethod(request.Method, out var method)
                && method == PaymentMethodEnum.CreditCard
                && !_cardLimiter.TryAcquire(HttpContext.Connection.RemoteIpAddress?.ToString()))
                throw PaymentFlowException.TooManyRequests();

            Response.Headers["Cache-Control"] = "no-store";
            return Ok(await _checkoutService.CheckoutAsync(code, request, GetClientIp(), ct));
        }

        /// <summary>Situação para o polling da tela (lê só do banco).</summary>
        [HttpGet("{code}/status")]
        [ProducesResponseType(typeof(PaymentStatusInfo), StatusCodes.Status200OK)]
        public IActionResult Status(string code)
        {
            Response.Headers["Cache-Control"] = "no-store";
            return Ok(_checkoutService.GetStatus(code));
        }

        /// <summary>PDF do boleto, servido pela API (nunca redireciona para o endereço do provedor).</summary>
        [HttpGet("{code}/boleto/{paymentId:long}.pdf")]
        [Produces("application/pdf")]
        public async Task<IActionResult> BoletoPdf(string code, long paymentId, CancellationToken ct)
        {
            var file = await _checkoutService.GetBoletoPdfAsync(code, paymentId, ct);
            Response.Headers["Cache-Control"] = "no-store";
            Response.Headers["Content-Disposition"] = "inline; filename=\"boleto.pdf\"";
            return File(file.Content, "application/pdf");
        }

        /// <summary>Troca o cartão da recorrência.</summary>
        [SensitivePayload]
        [EnableRateLimiting(Initializer.PAY_CARD_RATE_LIMIT_POLICY)]
        [HttpPost("{code}/card")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangeCard(string code, [FromBody] ChangeCardRequest request, CancellationToken ct)
        {
            if (request == null)
                throw PaymentFlowException.InvalidRequest();
            await _changeCardValidator.ValidateAndThrowMonexUpAsync(request);
            Response.Headers["Cache-Control"] = "no-store";
            var card = await _checkoutService.ChangeCardAsync(code, request, GetClientIp(), ct);
            return Ok(new { card });
        }

        /// <summary>IP do pagador para a análise antifraude do provedor (atrás do ingress vem em X-Forwarded-For).</summary>
        private string GetClientIp()
        {
            var forwarded = Request.Headers["X-Forwarded-For"].ToString();
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var first = forwarded.Split(',').Select(x => x.Trim()).FirstOrDefault(x => x.Length > 0);
                if (first != null && System.Net.IPAddress.TryParse(first, out var parsed))
                    return parsed.ToString();
            }
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }
    }
}
