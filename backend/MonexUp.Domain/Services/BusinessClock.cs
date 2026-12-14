using System;

namespace MonexUp.Domain.Impl.Services
{
    /// <summary>Datas de negócio (vencimento, início) no fuso America/Sao_Paulo.</summary>
    public static class BusinessClock
    {
        private static readonly TimeZoneInfo Zone = ResolveZone();

        private static TimeZoneInfo ResolveZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
            }
            catch (TimeZoneNotFoundException)
            {
                // Windows sem ICU: o mesmo fuso tem outro id.
                return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
            }
        }

        /// <summary>Hoje em Brasília (só a data, Kind Unspecified).</summary>
        public static DateTime Today(DateTime? utcNow = null)
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow ?? DateTime.UtcNow, DateTimeKind.Utc), Zone);
            return DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified);
        }
    }
}
