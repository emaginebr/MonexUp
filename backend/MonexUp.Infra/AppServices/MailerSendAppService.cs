using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.DTO.MailerSend;
using MonexUp.DTO.Settings;
using MonexUp.Infra.Interfaces.AppServices;

namespace DB.Infra.AppServices
{
    public class MailerSendAppService : IMailerSendAppService
    {
        public const string HTTP_CLIENT_NAME = "MailerSend";

        private static readonly JsonSerializerOptions JSON_OPTIONS = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly MailerSendSettings _settings;
        private readonly ILogger<MailerSendAppService> _logger;

        public MailerSendAppService(IHttpClientFactory httpClientFactory, IOptions<MailerSendSettings> settings,
            ILogger<MailerSendAppService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<MailerSendResult> SendAsync(MailerSendEmailInfo email, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(email);
            if (email.From == null)
                email.From = new MailerSendRecipientInfo { Email = _settings.FromEmail, Name = _settings.FromName };

            using var response = await PostAsync("email", email, cancellationToken);

            var result = new MailerSendResult
            {
                MessageId = response.Headers.TryGetValues("x-message-id", out var ids) ? ids.FirstOrDefault() : null,
                Paused = response.Headers.TryGetValues("x-send-paused", out var paused)
                    && string.Equals(paused.FirstOrDefault(), "true", StringComparison.OrdinalIgnoreCase),
                QuotaRemaining = ReadIntHeader(response, "x-apiquota-remaining")
            };

            // 202 com JSON = avisos de supressão (SOME_SUPPRESSED / ALL_SUPPRESSED)
            if (response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                var warning = await response.Content.ReadFromJsonAsync<MailerSendWarningResponse>(JSON_OPTIONS, cancellationToken);
                result.AllSuppressed = warning?.Warnings?.Any(w => w.Type == "ALL_SUPPRESSED") == true;
                result.SuppressedRecipients = warning?.Warnings?
                    .SelectMany(w => w.Recipients ?? new())
                    .Select(r => r.Email)
                    .Distinct()
                    .ToList() ?? new();
                if (result.SuppressedRecipients.Count > 0)
                    _logger.LogWarning("MailerSend suprimiu {Count} destinatário(s) da mensagem {MessageId}",
                        result.SuppressedRecipients.Count, result.MessageId);
            }

            _logger.LogInformation("MailerSend aceitou a mensagem {MessageId} (pausada: {Paused}, cota restante: {Quota})",
                result.MessageId, result.Paused, result.QuotaRemaining);
            return result;
        }

        private async Task<HttpResponseMessage> PostAsync<T>(string path, T payload, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiToken))
                throw new MailerSendException("MailerSend__ApiToken não configurado.");
            if (string.IsNullOrWhiteSpace(_settings.FromEmail))
                throw new MailerSendException("MailerSend__FromEmail não configurado.");

            var client = _httpClientFactory.CreateClient(HTTP_CLIENT_NAME);
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(payload, options: JSON_OPTIONS)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiToken.Trim());
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                throw new MailerSendException($"MailerSend indisponível: {ex.Message}", inner: ex);
            }

            if (response.IsSuccessStatusCode)
                return response;

            using (response)
                throw await BuildExceptionAsync(response, cancellationToken);
        }

        private async Task<MailerSendException> BuildExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            var status = response.StatusCode;
            MailerSendErrorInfo error = null;
            try
            {
                error = await response.Content.ReadFromJsonAsync<MailerSendErrorInfo>(JSON_OPTIONS, cancellationToken);
            }
            catch (JsonException ex)
            {
                _logger.LogDebug(ex, "MailerSend: corpo de erro não é JSON (HTTP {Status})", (int)status);
            }

            return status switch
            {
                HttpStatusCode.Unauthorized => new MailerSendException("MailerSend: token inválido (MailerSend__ApiToken).", status),
                HttpStatusCode.Forbidden => new MailerSendException(
                    $"MailerSend: sem permissão para esta operação ({error?.Message ?? "verifique o token e o plano"}).", status),
                (HttpStatusCode)422 => new MailerSendException($"MailerSend: {FormatValidation(error)}", status, errors: error?.Errors),
                (HttpStatusCode)429 => new MailerSendException(
                    $"MailerSend: {(error?.Message?.Contains("MS42901") == true ? "cota diária da API esgotada" : "limite de requisições por minuto atingido")}.",
                    status,
                    retryAfterSeconds: response.Headers.RetryAfter?.Delta is { } delta ? (int)delta.TotalSeconds : ReadIntHeader(response, "retry-after")),
                _ => new MailerSendException($"MailerSend: HTTP {(int)status} {error?.Message}".Trim(), status)
            };
        }

        private static int? ReadIntHeader(HttpResponseMessage response, string name)
            => response.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out var value)
                ? value
                : null;

        private static string FormatValidation(MailerSendErrorInfo error)
        {
            if (error == null || string.IsNullOrWhiteSpace(error.Message))
                return "dados inválidos.";
            var details = error.Errors?.SelectMany(kv => kv.Value.Select(v => $"{kv.Key}: {v}")).ToList();
            return details is { Count: > 0 } ? $"{error.Message} ({string.Join("; ", details)})" : error.Message;
        }
    }
}
