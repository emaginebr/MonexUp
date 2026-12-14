using System;
using System.Collections.Generic;

namespace MonexUp.DTO.Settings
{
    public enum AsaasEnvironment
    {
        Sandbox = 0,
        Production = 1
    }

    /// <summary>
    /// Configuração do provedor de pagamento (skill dotnet-asaas). Conta única do MonexUp.
    /// Sem <see cref="ApiKey"/> o pagamento fica desligado e a API sobe normalmente.
    /// </summary>
    public class AsaasSettings
    {
        public const string SECTION_NAME = "Asaas";
        public const string SANDBOX_API_URL = "https://api-sandbox.asaas.com/v3/";
        public const string PRODUCTION_API_URL = "https://api.asaas.com/v3/";
        public const string SANDBOX_KEY_PREFIX = "$aact_hmlg_";
        public const string PRODUCTION_KEY_PREFIX = "$aact_prod_";

        /// <summary>Sandbox (padrão, seguro) ou Production.</summary>
        public AsaasEnvironment Environment { get; set; } = AsaasEnvironment.Sandbox;

        /// <summary>SECRET (MONEXUP_PAYMENT_API_KEY). Vazio = pagamento desligado.</summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>Opcional: sobrescreve a URL do ambiente.</summary>
        public string ApiUrl { get; set; }

        /// <summary>SECRET (MONEXUP_PAYMENT_WEBHOOK_TOKEN). Obrigatório quando há chave.</summary>
        public string WebhookToken { get; set; } = string.Empty;

        public string UserAgent { get; set; } = "MonexUp";

        public int TimeoutSeconds { get; set; } = 30;

        public bool IsProduction => Environment == AsaasEnvironment.Production;

        /// <summary>Pagamento ligado: só existe com chave configurada.</summary>
        public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey);

        public string ResolveApiUrl()
        {
            var url = string.IsNullOrWhiteSpace(ApiUrl)
                ? (IsProduction ? PRODUCTION_API_URL : SANDBOX_API_URL)
                : ApiUrl.Trim();
            return url.EndsWith('/') ? url : url + "/";
        }

        /// <summary>Erros de configuração. As mensagens nomeiam o item, nunca o valor.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (!IsEnabled)
            {
                // Pagamento desligado: nada a validar.
                return errors;
            }

            var key = ApiKey.Trim();
            if (IsProduction && key.StartsWith(SANDBOX_KEY_PREFIX, StringComparison.Ordinal))
                errors.Add("Asaas:ApiKey é uma chave de Sandbox e Asaas:Environment = Production.");
            else if (!IsProduction && key.StartsWith(PRODUCTION_KEY_PREFIX, StringComparison.Ordinal))
                errors.Add("Asaas:ApiKey é uma chave de Produção e Asaas:Environment = Sandbox.");

            if (string.IsNullOrWhiteSpace(WebhookToken))
                errors.Add("Asaas:WebhookToken é obrigatório quando Asaas:ApiKey está configurada.");
            if (!Uri.TryCreate(ResolveApiUrl(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                errors.Add("Asaas:ApiUrl deve ser um endereço HTTPS.");
            if (TimeoutSeconds <= 0)
                errors.Add("Asaas:TimeoutSeconds deve ser maior que zero.");
            return errors;
        }
    }
}
