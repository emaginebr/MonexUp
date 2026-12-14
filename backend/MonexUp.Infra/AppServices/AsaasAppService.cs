using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Settings;
using MonexUp.Infra.Interfaces.AppServices;

namespace DB.Infra.AppServices
{
    public class AsaasAppService : IAsaasAppService
    {
        public const string HTTP_CLIENT_NAME = "Asaas";

        private static readonly JsonSerializerOptions JSON_OPTIONS = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNameCaseInsensitive = true
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AsaasSettings _settings;
        private readonly ILogger<AsaasAppService> _logger;

        public AsaasAppService(IHttpClientFactory httpClientFactory, IOptions<AsaasSettings> settings,
            ILogger<AsaasAppService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        public bool IsEnabled => _settings.IsEnabled;

        // ---------- Clientes ----------

        public Task<AsaasCustomerInfo> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            request.CpfCnpj = OnlyDigits(request.CpfCnpj);
            return SendAsync<AsaasCustomerInfo>(HttpMethod.Post, "customers", request, cancellationToken);
        }

        public async Task<AsaasCustomerInfo> FindCustomerByCpfCnpjAsync(string cpfCnpj, CancellationToken cancellationToken = default)
        {
            var list = await SendAsync<AsaasListResponse<AsaasCustomerInfo>>(HttpMethod.Get,
                $"customers?cpfCnpj={Uri.EscapeDataString(OnlyDigits(cpfCnpj))}", null, cancellationToken);
            return list.Data.FirstOrDefault(c => !c.Deleted);
        }

        public async Task<AsaasCustomerInfo> GetCustomerAsync(string customerId, CancellationToken cancellationToken = default)
        {
            try
            {
                var customer = await SendAsync<AsaasCustomerInfo>(HttpMethod.Get, $"customers/{Escape(customerId)}", null, cancellationToken);
                return customer.Deleted ? null : customer;
            }
            catch (AsaasException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // ---------- Cobranças ----------

        public async Task<AsaasPaymentInfo> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.BillingType == AsaasBillingType.CREDIT_CARD && string.IsNullOrWhiteSpace(request.RemoteIp))
                throw new ArgumentException("RemoteIp é obrigatório em cobrança no cartão.", nameof(request));

            var payment = await SendAsync<AsaasPaymentInfo>(HttpMethod.Post, "payments", request, cancellationToken);
            // Nunca logar o request: pode conter número do cartão/CCV.
            _logger.LogInformation("Pagamento ({Environment}) criou a cobrança {PaymentId} ({BillingType}) com status {Status}",
                _settings.Environment, payment.Id, payment.BillingType, payment.Status);
            return payment;
        }

        public async Task<AsaasPaymentInfo> GetPaymentAsync(string paymentId, CancellationToken cancellationToken = default)
        {
            try
            {
                return await SendAsync<AsaasPaymentInfo>(HttpMethod.Get, $"payments/{Escape(paymentId)}", null, cancellationToken);
            }
            catch (AsaasException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public Task<AsaasPixQrCodeInfo> GetPixQrCodeAsync(string paymentId, CancellationToken cancellationToken = default)
            => SendAsync<AsaasPixQrCodeInfo>(HttpMethod.Get, $"payments/{Escape(paymentId)}/pixQrCode", null, cancellationToken);

        public Task<AsaasBoletoInfo> GetBoletoAsync(string paymentId, CancellationToken cancellationToken = default)
            => SendAsync<AsaasBoletoInfo>(HttpMethod.Get, $"payments/{Escape(paymentId)}/identificationField", null, cancellationToken);

        public async Task<AsaasFileResult> GetBoletoPdfAsync(string paymentId, CancellationToken cancellationToken = default)
        {
            var payment = await GetPaymentAsync(paymentId, cancellationToken);
            if (payment == null || string.IsNullOrWhiteSpace(payment.BankSlipUrl))
                throw new AsaasException("Boleto não encontrado.", HttpStatusCode.NotFound);

            // Só baixa de um endereço HTTPS do próprio provedor (evita SSRF por URL inesperada).
            if (!Uri.TryCreate(payment.BankSlipUrl, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !(uri.Host.Equals("asaas.com", StringComparison.OrdinalIgnoreCase)
                     || uri.Host.EndsWith(".asaas.com", StringComparison.OrdinalIgnoreCase)))
            {
                throw new AsaasException("Endereço do boleto inválido.");
            }

            var client = _httpClientFactory.CreateClient(HTTP_CLIENT_NAME);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.TryAddWithoutValidation("Accept", "application/pdf");
            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (Exception ex) when ((ex is HttpRequestException || ex is TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                throw new AsaasException("Provedor indisponível.", inner: ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                    throw new AsaasException($"Boleto indisponível: HTTP {(int)response.StatusCode}.", response.StatusCode);
                var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                var contentType = response.Content.Headers.ContentType?.MediaType;
                if (!string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                    throw new AsaasException("O provedor não devolveu um PDF.", response.StatusCode);
                return new AsaasFileResult { Content = content, ContentType = "application/pdf" };
            }
        }

        public Task<AsaasPaymentInfo> RefundPaymentAsync(string paymentId, AsaasRefundRequest request = null, CancellationToken cancellationToken = default)
            => SendAsync<AsaasPaymentInfo>(HttpMethod.Post, $"payments/{Escape(paymentId)}/refund",
                request ?? new AsaasRefundRequest(), cancellationToken);

        public async Task CancelPaymentAsync(string paymentId, CancellationToken cancellationToken = default)
        {
            try
            {
                await SendAsync<JsonElement>(HttpMethod.Delete, $"payments/{Escape(paymentId)}", null, cancellationToken);
            }
            catch (AsaasException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogInformation("Cobrança {PaymentId} já não existe no provedor; cancelamento ignorado.", paymentId);
            }
        }

        // ---------- Cartão ----------

        public Task<AsaasCreditCardResult> TokenizeCreditCardAsync(AsaasTokenizeCardRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.RemoteIp))
                throw new ArgumentException("RemoteIp é obrigatório ao tokenizar o cartão.", nameof(request));
            return SendAsync<AsaasCreditCardResult>(HttpMethod.Post, "creditCard/tokenizeCreditCard", request, cancellationToken);
        }

        // ---------- Assinaturas ----------

        public Task<AsaasSubscriptionInfo> CreateSubscriptionAsync(AsaasSubscriptionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.BillingType == AsaasBillingType.CREDIT_CARD && string.IsNullOrWhiteSpace(request.RemoteIp))
                throw new ArgumentException("RemoteIp é obrigatório em assinatura no cartão.", nameof(request));
            return SendAsync<AsaasSubscriptionInfo>(HttpMethod.Post, "subscriptions", request, cancellationToken);
        }

        public Task<AsaasListResponse<AsaasPaymentInfo>> ListSubscriptionPaymentsAsync(string subscriptionId, int offset = 0, int limit = 50, CancellationToken cancellationToken = default)
            => SendAsync<AsaasListResponse<AsaasPaymentInfo>>(HttpMethod.Get,
                $"subscriptions/{Escape(subscriptionId)}/payments?offset={offset}&limit={limit}", null, cancellationToken);

        public Task<AsaasSubscriptionInfo> UpdateSubscriptionCreditCardAsync(string subscriptionId, AsaasSubscriptionCreditCardRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.RemoteIp))
                throw new ArgumentException("RemoteIp é obrigatório ao trocar o cartão.", nameof(request));
            return SendAsync<AsaasSubscriptionInfo>(HttpMethod.Put, $"subscriptions/{Escape(subscriptionId)}/creditCard", request, cancellationToken);
        }

        public async Task DeleteSubscriptionAsync(string subscriptionId, CancellationToken cancellationToken = default)
        {
            try
            {
                await SendAsync<JsonElement>(HttpMethod.Delete, $"subscriptions/{Escape(subscriptionId)}", null, cancellationToken);
            }
            catch (AsaasException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogInformation("Assinatura {SubscriptionId} já não existe no provedor; exclusão ignorada.", subscriptionId);
            }
        }

        // ---------- HTTP ----------

        private async Task<T> SendAsync<T>(HttpMethod method, string path, object payload, CancellationToken cancellationToken)
        {
            if (!_settings.IsEnabled)
                throw new AsaasException("Pagamento desligado: Asaas__ApiKey não configurado.");

            var client = _httpClientFactory.CreateClient(HTTP_CLIENT_NAME);
            using var request = new HttpRequestMessage(method, path);
            if (payload != null)
                request.Content = JsonContent.Create(payload, payload.GetType(), options: JSON_OPTIONS);
            // Chave por requisição: nunca alterar DefaultRequestHeaders de um HttpClient compartilhado.
            request.Headers.TryAddWithoutValidation("access_token", _settings.ApiKey.Trim());

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (Exception ex) when ((ex is HttpRequestException || ex is TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Provedor de pagamento indisponível em {Method} {Path}", method, path);
                throw new AsaasException("Provedor de pagamento indisponível.", inner: ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                    throw await BuildExceptionAsync(response, cancellationToken);

                if (typeof(T) == typeof(JsonElement) && response.Content.Headers.ContentLength == 0)
                    return default;

                var body = await response.Content.ReadFromJsonAsync<T>(JSON_OPTIONS, cancellationToken);
                return body ?? throw new AsaasException($"Resposta vazia em {method} {path}.", response.StatusCode);
            }
        }

        private async Task<AsaasException> BuildExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            var status = response.StatusCode;
            AsaasErrorResponse error = null;
            try
            {
                error = await response.Content.ReadFromJsonAsync<AsaasErrorResponse>(JSON_OPTIONS, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException)
            {
                _logger.LogDebug("Corpo de erro do provedor ausente ou não-JSON (HTTP {Status}).", (int)status);
            }

            var codes = error?.Errors?.Select(e => e.Code).Where(c => !string.IsNullOrWhiteSpace(c)).ToList()
                ?? new List<string>();
            // A descrição pode ecoar dados pessoais: não logar.
            var description = error?.Errors?.FirstOrDefault()?.Description;

            _logger.LogWarning("Provedor de pagamento ({Environment}) respondeu HTTP {Status} com códigos {Codes}",
                _settings.Environment, (int)status, string.Join(",", codes));

            if (status == HttpStatusCode.Unauthorized)
                return new AsaasException("Chave de API inválida ou de outro ambiente.", status, codes);
            if (status == HttpStatusCode.Forbidden)
                return new AsaasException("Sem permissão para esta operação.", status, codes);
            if (status == HttpStatusCode.NotFound)
                return new AsaasException("Recurso não encontrado.", status, codes);
            if ((int)status == 429)
                return new AsaasException("Limite de requisições atingido.", status, codes);
            if (status == HttpStatusCode.BadRequest)
                return new AsaasException(description ?? "Dados inválidos.", status, codes);
            return new AsaasException($"HTTP {(int)status}.", status, codes);
        }

        private static string Escape(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Id do provedor vazio.", nameof(id));
            return Uri.EscapeDataString(id.Trim());
        }

        private static string OnlyDigits(string value) => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
