using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Payment;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    /// <summary>
    /// Cobranças criadas por membros da rede. Sem <c>[ApiController]</c> de propósito: erro de binding não pode
    /// devolver o corpo (CPF) no ProblemDetails; o corpo nulo vira <c>invalid_request</c>.
    /// </summary>
    [Route("[controller]")]
    [Authorize]
    [PaymentErrors(ExposeValidationMessage = true)]
    public class ChargeController : ControllerBase
    {
        private readonly IChargeService _chargeService;
        private readonly IValidator<ChargeInsertInfo> _insertValidator;

        public ChargeController(IChargeService chargeService, IValidator<ChargeInsertInfo> insertValidator)
        {
            _chargeService = chargeService;
            _insertValidator = insertValidator;
        }

        /// <summary>Cria a cobrança (avulsa ou recorrente) e envia o link ao cliente por email. O vendedor é o usuário logado.</summary>
        [SensitivePayload]
        [HttpPost("create")]
        [ProducesResponseType(typeof(ChargeCreatedInfo), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] ChargeInsertInfo info, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession() ?? throw new UnauthorizedException();
            if (info == null)
                throw PaymentFlowException.InvalidRequest();
            await _insertValidator.ValidateAndThrowMonexUpAsync(info);
            var created = await _chargeService.CreateAsync(info, session.UserId, ct);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        /// <summary>Cancela a cobrança. Criador, gestor da rede ou admin.</summary>
        [HttpPost("{orderId:long}/cancel")]
        public async Task<IActionResult> Cancel(long orderId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession() ?? throw new UnauthorizedException();
            var status = await _chargeService.CancelAsync(orderId, session.UserId, session.IsAdmin, ct);
            return Ok(new { status });
        }

        /// <summary>Reenvia o link de pagamento ao cliente por email.</summary>
        [HttpPost("{orderId:long}/resend")]
        public async Task<IActionResult> Resend(long orderId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession() ?? throw new UnauthorizedException();
            await _chargeService.ResendAsync(orderId, session.UserId, session.IsAdmin, ct);
            return NoContent();
        }
    }
}
