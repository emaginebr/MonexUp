using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MonexUp.Application;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Services;
using Xunit;

namespace MonexUp.UnitTests.Application
{
    public class PaymentWiringTests
    {
        [Fact]
        public void PaymentServices_ResolveFromContainer()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Payments:PublicBaseUrl"] = "http://localhost:3000",
                // O pagamento depende de IS3AppService (URL da foto do produto); valores falsos e não secretos.
                ["S3:ServiceUrl"] = "http://localhost:9000",
                ["S3:BucketName"] = "test-bucket",
                ["S3:Folder"] = "test",
                ["S3:AccessKey"] = "test-access",
                ["S3:SecretKey"] = "test-secret"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            Initializer.Configure(services, new ConfigurationParam
            {
                ConnectionString = "Host=localhost;Database=x;Username=x;Password=x"
            }, configuration);

            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            using var scope = provider.CreateScope();
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IChargeService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPaymentCheckoutService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPaymentWebhookService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPaymentReconciliationService>());
        }

        [Fact]
        public void NewPublicCode_IsUrlSafeAndUnique()
        {
            var a = ChargeService.NewPublicCode();
            var b = ChargeService.NewPublicCode();
            Assert.NotEqual(a, b);
            Assert.Equal(24, a.Length);
            Assert.DoesNotContain("+", a);
            Assert.DoesNotContain("/", a);
            Assert.DoesNotContain("=", a);
        }

        [Fact]
        public void BusinessClock_TodayIsDateOnly()
        {
            var today = BusinessClock.Today(new System.DateTime(2026, 12, 15, 1, 30, 0, System.DateTimeKind.Utc));
            Assert.Equal(new System.DateTime(2026, 12, 14), today);
        }
    }
}
