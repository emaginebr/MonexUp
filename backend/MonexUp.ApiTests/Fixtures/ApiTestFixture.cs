using Flurl;
using Flurl.Http;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MonexUp.ApiTests.Fixtures
{
    public class ApiTestFixture : IAsyncLifetime
    {
        public string BaseUrl { get; private set; } = string.Empty;
        public string LofnApiUrl { get; private set; } = string.Empty;
        public string AbacatePayApiKey { get; private set; } = string.Empty;
        public string AuthToken { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public AuthUserResponse? RegisteredUser { get; private set; }

        public const string DefaultPassword = "ApiTests2026";

        /// <summary>
        /// Lofn and ProxyPay still validate NAuth tokens (spec 013, FR-015). With the MonexUp
        /// own JWT, flows that call Lofn directly or provision ProxyPay stores cannot run.
        /// </summary>
        public const string ExternalAuthPendingSkipReason =
            "Lofn/ProxyPay still validate NAuth tokens (spec 013 FR-015); MonexUp JWT is rejected until the providers accept it.";

        private IConfiguration _configuration = null!;
        private string _userAgent = "MonexUp.ApiTests/1.0";
        private string _deviceFingerprint = "api-test-device";
        private string _tenant = string.Empty;

        public async Task InitializeAsync()
        {
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.Test.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            BaseUrl = _configuration["ApiBaseUrl"] ?? throw new Exception("ApiBaseUrl not configured");
            LofnApiUrl = _configuration["LofnApiUrl"] ?? throw new Exception("LofnApiUrl not configured");
            AbacatePayApiKey = _configuration["AbacatePayApiKey"] ?? string.Empty;

            _tenant = _configuration["Auth:Tenant"] ?? "monexup";
            _userAgent = _configuration["Auth:UserAgent"] ?? "MonexUp.ApiTests/1.0";
            _deviceFingerprint = _configuration["Auth:DeviceFingerprint"] ?? "api-test-device";

            // Autenticação própria do MonexUp (spec 013): cada sessão de testes cadastra uma
            // conta nova via POST /Auth/register e obtém o token via POST /Auth/login.
            // Auth:Email é opcional — se configurado e já existente (409), apenas faz login.
            var password = _configuration["Auth:Password"] ?? DefaultPassword;
            var configuredEmail = _configuration["Auth:Email"];
            Email = string.IsNullOrWhiteSpace(configuredEmail)
                ? $"apitest-{Guid.NewGuid():N}@{_configuration["Auth:EmailDomain"] ?? "apitests.monexup.local"}"
                : configuredEmail.Trim().ToLowerInvariant();

            try
            {
                var registerResponse = await CreateAnonymousRequest("/Auth/register")
                    .AllowHttpStatus(409)
                    .PostJsonAsync(new
                    {
                        name = _configuration["Auth:Name"] ?? "MonexUp Api Tests",
                        email = Email,
                        password
                    });

                if (registerResponse.StatusCode != 409)
                {
                    var registered = await registerResponse.GetJsonAsync<AuthResultResponse>();
                    RegisteredUser = registered?.User;
                }

                var login = await CreateAnonymousRequest("/Auth/login")
                    .PostJsonAsync(new { email = Email, password })
                    .ReceiveJson<AuthResultResponse>();

                AuthToken = login?.Token ?? string.Empty;
                RegisteredUser ??= login?.User;
            }
            catch (FlurlHttpException ex)
            {
                var body = await ex.GetResponseStringAsync();
                throw new Exception($"Failed to authenticate for API tests via /Auth/register + /Auth/login. Status: {ex.StatusCode}. Body: {body}. Ensure the MonexUp API is running at {BaseUrl}", ex);
            }

            if (string.IsNullOrWhiteSpace(AuthToken))
                throw new Exception("POST /Auth/login returned no token.");
        }

        public Task DisposeAsync() => Task.CompletedTask;

        public IFlurlRequest CreateAuthenticatedRequest(string path)
        {
            return new Url(BaseUrl)
                .AppendPathSegment(path)
                .WithOAuthBearerToken(AuthToken)
                .WithHeader("X-Tenant-Id", _tenant)
                .WithHeader("User-Agent", _userAgent)
                .WithHeader("X-Device-Fingerprint", _deviceFingerprint);
        }

        public IFlurlRequest CreateAnonymousRequest(string path)
        {
            return new Url(BaseUrl)
                .AppendPathSegment(path)
                .WithHeader("X-Tenant-Id", _tenant)
                .WithHeader("User-Agent", _userAgent)
                .WithHeader("X-Device-Fingerprint", _deviceFingerprint)
                .WithAutoRedirect(true);
        }

        public IFlurlRequest CreateLofnAuthenticatedRequest(string path)
        {
            return new Url(LofnApiUrl)
                .AppendPathSegment(path)
                .WithOAuthBearerToken(AuthToken)
                .WithHeader("X-Tenant-Id", _tenant)
                .WithHeader("User-Agent", _userAgent)
                .WithHeader("X-Device-Fingerprint", _deviceFingerprint);
        }

        public long ExtractUserIdFromToken()
        {
            if (string.IsNullOrWhiteSpace(AuthToken))
                throw new InvalidOperationException("AuthToken not available; InitializeAsync must run first.");

            var parts = AuthToken.Split('.');
            if (parts.Length < 2)
                throw new InvalidOperationException($"AuthToken is not a valid JWT. Token: {Truncate(AuthToken, 80)}");

            var payload = Base64UrlDecode(parts[1]);
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            foreach (var name in new[] { "sub", "userId", "nameid" })
            {
                if (root.TryGetProperty(name, out var prop))
                {
                    if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var n)) return n;
                    if (prop.ValueKind == JsonValueKind.String && long.TryParse(prop.GetString(), out var s)) return s;
                }
            }

            throw new InvalidOperationException(
                $"JWT payload does not contain a recognizable userId claim. Payload: {Truncate(payload, 200)}");
        }

        private static byte[] Base64UrlDecodeBytes(string input)
        {
            var padded = input.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }
            return Convert.FromBase64String(padded);
        }

        private static string Base64UrlDecode(string input) =>
            System.Text.Encoding.UTF8.GetString(Base64UrlDecodeBytes(input));

        private static string Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? string.Empty :
            value.Length <= max ? value : value.Substring(0, max) + "...";

        private class AuthResultResponse
        {
            [JsonPropertyName("token")]
            public string Token { get; set; } = string.Empty;
            [JsonPropertyName("expiresAt")]
            public DateTime ExpiresAt { get; set; }
            [JsonPropertyName("user")]
            public AuthUserResponse? User { get; set; }
        }
    }

    public class AuthUserResponse
    {
        [JsonPropertyName("userId")]
        public long UserId { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
    }
}
