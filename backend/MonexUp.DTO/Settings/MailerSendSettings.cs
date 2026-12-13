namespace MonexUp.DTO.Settings
{
    /// <summary>Configuração do envio de email via MailerSend (skill dotnet-mailersend).</summary>
    public class MailerSendSettings
    {
        public const string SECTION = "MailerSend";
        public const string DEFAULT_API_URL = "https://api.mailersend.com/v1/";

        /// <summary>SECRET (MONEXUP_MAILERSEND_API_TOKEN). Nunca no Git.</summary>
        public string ApiToken { get; set; } = string.Empty;
        public string ApiUrl { get; set; } = DEFAULT_API_URL;
        /// <summary>Remetente (domínio verificado na MailerSend).</summary>
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 30;
    }
}
