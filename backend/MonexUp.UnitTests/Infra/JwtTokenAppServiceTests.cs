using DB.Infra.AppServices;
using Microsoft.Extensions.Options;
using MonexUp.DTO.Settings;
using System.IdentityModel.Tokens.Jwt;

namespace MonexUp.UnitTests.Infra
{
    public class JwtTokenAppServiceTests
    {
        private const string Secret = "unit-test-secret-with-at-least-32-bytes!!";

        private static JwtTokenAppService CreateService(int? expirationDays = null)
        {
            var settings = new JwtSettings { Secret = Secret, Issuer = "monexup", Audience = "monexup" };
            if (expirationDays.HasValue)
                settings.ExpirationDays = expirationDays.Value;
            return new JwtTokenAppService(Options.Create(settings));
        }

        private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

        [Fact]
        public void Generate_ShouldIncludeSubEmailAndNameClaims()
        {
            var (token, _) = CreateService().Generate(42, "joao@ex.com", "João Silva");

            var jwt = Read(token);
            Assert.Equal("42", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
            Assert.Equal("joao@ex.com", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value);
            Assert.Equal("João Silva", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Name).Value);
            Assert.Equal("monexup", jwt.Issuer);
            Assert.Contains("monexup", jwt.Audiences);
        }

        [Fact]
        public void Generate_WithoutRoles_ShouldNotIncludeRoleClaim()
        {
            var (token, _) = CreateService().Generate(42, "joao@ex.com", "João Silva");

            Assert.DoesNotContain(Read(token).Claims, c => c.Type == "role");
        }

        [Fact]
        public void Generate_WithAdminRole_ShouldIncludeRoleAdminClaim()
        {
            var (token, _) = CreateService().Generate(42, "joao@ex.com", "João Silva", new[] { "admin" });

            Assert.Contains(Read(token).Claims, c => c.Type == "role" && c.Value == "admin");
        }

        [Fact]
        public void Generate_ExpClaim_ShouldEqualReturnedExpiresAt()
        {
            var (token, expiresAt) = CreateService().Generate(42, "joao@ex.com", "João Silva");

            var jwt = Read(token);
            Assert.Equal(DateTimeKind.Utc, expiresAt.Kind);
            Assert.Equal(expiresAt, jwt.ValidTo);
            var exp = long.Parse(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Exp).Value);
            Assert.Equal(new DateTimeOffset(expiresAt).ToUnixTimeSeconds(), exp);
        }

        [Fact]
        public void Generate_WithDefaultSettings_ShouldExpireIn90Days()
        {
            Assert.Equal(90, JwtSettings.DEFAULT_EXPIRATION_DAYS);
            var before = DateTime.UtcNow;

            var (_, expiresAt) = CreateService().Generate(42, "joao@ex.com", "João Silva");

            Assert.InRange(expiresAt, before.AddDays(90).AddSeconds(-1), DateTime.UtcNow.AddDays(90).AddSeconds(1));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(30)]
        public void Generate_ShouldRespectConfiguredExpirationDays(int days)
        {
            var before = DateTime.UtcNow;

            var (token, expiresAt) = CreateService(days).Generate(42, "joao@ex.com", "João Silva");

            Assert.InRange(expiresAt, before.AddDays(days).AddSeconds(-1), DateTime.UtcNow.AddDays(days).AddSeconds(1));
            Assert.Equal(expiresAt, Read(token).ValidTo);
        }
    }
}
