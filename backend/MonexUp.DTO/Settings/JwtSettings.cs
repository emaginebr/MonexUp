namespace MonexUp.DTO.Settings
{
    public class JwtSettings
    {
        public const int DEFAULT_EXPIRATION_DAYS = 90;
        public const int MIN_SECRET_BYTES = 32;

        public string Secret { get; set; } = string.Empty;
        public string Issuer { get; set; } = "monexup";
        public string Audience { get; set; } = "monexup";
        public int ExpirationDays { get; set; } = DEFAULT_EXPIRATION_DAYS;
    }
}
