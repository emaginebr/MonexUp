using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MonexUp.DTO.Settings;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;

namespace DB.Infra.AppServices
{
    public class JwtTokenAppService : IJwtTokenAppService
    {
        private readonly JwtSettings _settings;

        public JwtTokenAppService(IOptions<JwtSettings> settings)
        {
            _settings = settings.Value;
        }

        public (string Token, DateTime ExpiresAt) Generate(long userId, string email, string name, IEnumerable<string> roles = null)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, userId.ToString(CultureInfo.InvariantCulture)),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new(JwtRegisteredClaimNames.Email, email),
                new(JwtRegisteredClaimNames.Name, name)
            };
            if (roles != null)
                claims.AddRange(roles.Select(role => new Claim("role", role)));

            var now = DateTime.UtcNow;
            // `exp` tem granularidade de segundos: truncar garante expiresAt == exp do token.
            var expiresAt = TruncateToSeconds(now.AddDays(_settings.ExpirationDays));

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: credentials);

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }

        private static DateTime TruncateToSeconds(DateTime value) =>
            new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), value.Kind);
    }
}
