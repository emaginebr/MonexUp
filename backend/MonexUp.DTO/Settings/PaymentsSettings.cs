namespace MonexUp.DTO.Settings
{
    /// <summary>Configuração neutra dos pagamentos do MonexUp.</summary>
    public class PaymentsSettings
    {
        public const string SECTION_NAME = "Payments";

        /// <summary>Base dos links enviados por email (ex.: https://monexup.com). O link é {base}/pay/{code}.</summary>
        public string PublicBaseUrl { get; set; } = string.Empty;

        public string BuildPayUrl(string publicCode)
        {
            var baseUrl = (PublicBaseUrl ?? string.Empty).Trim().TrimEnd('/');
            return $"{baseUrl}/pay/{publicCode}";
        }
    }
}
