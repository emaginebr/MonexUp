using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Settings;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    /// <summary>
    /// Avisos de pagamento do provedor. Autenticado por token em header, comparado em tempo constante; token inválido
    /// responde 401 sem ler o corpo. Depois de autenticado responde sempre 200 (o provedor pausa a fila se receber erro).
    /// Nunca loga o corpo.
    /// </summary>
    [Route("webhooks")]
    [AllowAnonymous]
    public class PaymentWebhookController : ControllerBase
    {
        public const string TOKEN_HEADER = "asaas-access-token";
        private const int MAX_BODY_BYTES = 256 * 1024;

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private readonly IPaymentWebhookService _webhookService;
        private readonly AsaasSettings _settings;
        private readonly ILogger<PaymentWebhookController> _logger;

        public PaymentWebhookController(
            IPaymentWebhookService webhookService,
            IOptions<AsaasSettings> settings,
            ILogger<PaymentWebhookController> logger)
        {
            _webhookService = webhookService;
            _settings = settings.Value;
            _logger = logger;
        }

        [HttpPost("payments")]
        public async Task<IActionResult> Receive(CancellationToken ct)
        {
            if (!IsAuthentic(Request.Headers[TOKEN_HEADER].ToString()))
                return Unauthorized();

            AsaasWebhookEvent webhookEvent = null;
            try
            {
                using var buffer = new MemoryStream();
                var chunk = new byte[8192];
                int read;
                while ((read = await Request.Body.ReadAsync(chunk.AsMemory(0, chunk.Length), ct)) > 0)
                {
                    if (buffer.Length + read > MAX_BODY_BYTES)
                    {
                        _logger.LogWarning("Aviso de pagamento acima do tamanho máximo; ignorado.");
                        return Ok();
                    }
                    buffer.Write(chunk, 0, read);
                }
                webhookEvent = JsonSerializer.Deserialize<AsaasWebhookEvent>(buffer.ToArray(), JsonOptions);
            }
            catch (JsonException ex)
            {
                // Só o tipo da falha: o corpo nunca vai para o log.
                _logger.LogWarning("Aviso de pagamento com corpo inválido ({Error}); ignorado.", ex.GetType().Name);
                return Ok();
            }

            try
            {
                await _webhookService.ReceiveAsync(webhookEvent, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // O serviço já guarda a falha no evento; aqui só garante o 200.
                _logger.LogError(ex, "Falha inesperada ao receber aviso de pagamento.");
            }
            return Ok();
        }

        private bool IsAuthentic(string received)
        {
            var expected = _settings.WebhookToken;
            if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(received))
                return false;
            // Hash dos dois lados: tamanhos iguais e comparação em tempo constante.
            var a = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(received));
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
