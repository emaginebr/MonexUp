using MonexUp.DTO.Settings;

namespace MonexUp.UnitTests.Infra
{
    public class AsaasSettingsTests
    {
        [Fact]
        public void Validate_WithoutApiKey_IsDisabledAndValid()
        {
            var s = new AsaasSettings();
            Assert.False(s.IsEnabled);
            Assert.Empty(s.Validate());
        }

        [Fact]
        public void Validate_ProductionKeyOutsideProduction_Fails()
        {
            var s = new AsaasSettings { Environment = AsaasEnvironment.Sandbox, ApiKey = "$aact_prod_secretvalue", WebhookToken = "t" };
            var errors = s.Validate();
            Assert.Single(errors);
            Assert.DoesNotContain("secretvalue", errors[0]);
        }

        [Fact]
        public void Validate_SandboxKeyInProduction_Fails()
        {
            var s = new AsaasSettings { Environment = AsaasEnvironment.Production, ApiKey = "$aact_hmlg_secretvalue", WebhookToken = "t" };
            Assert.Single(s.Validate());
        }

        [Fact]
        public void Validate_KeyWithoutWebhookToken_Fails()
        {
            var s = new AsaasSettings { ApiKey = "$aact_hmlg_x" };
            Assert.Single(s.Validate());
        }

        [Fact]
        public void ResolveApiUrl_FollowsEnvironment()
        {
            Assert.Equal(AsaasSettings.SANDBOX_API_URL, new AsaasSettings().ResolveApiUrl());
            Assert.Equal(AsaasSettings.PRODUCTION_API_URL, new AsaasSettings { Environment = AsaasEnvironment.Production }.ResolveApiUrl());
        }
    }
}
