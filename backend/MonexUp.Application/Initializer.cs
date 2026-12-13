using Microsoft.AspNetCore.Builder;
﻿using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using MonexUp.DTO.Auth;
using MonexUp.DTO.Settings;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using Core.Domain;
using Core.Domain.Cloud;
using Core.Domain.Repository;
using DB.Infra;
using DB.Infra.Context;
using DB.Infra.Repository;
using MonexUp.Domain.Impl.Core;
using MonexUp.Domain.Impl.Factory;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Core;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Options;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.Application.Validators;
using FluentValidation;
using MonexUp.DTO.ProductLink;
using MonexUp.DTO.Billing;

namespace MonexUp.Application
{
    public static class Initializer
    {

        // Configura o Npgsql com resiliência a quedas do banco:
        // - EnableRetryOnFailure: reexecuta operações em falhas transitórias (banco reiniciando/rede)
        // - CommandTimeout: comando não fica pendurado indefinidamente
        // - Connect Timeout curto + KeepAlive + poda de conexões ociosas: falha rápido e descarta
        //   sockets mortos, evitando travar o pool/threads e permitindo recuperação sem reiniciar.
        private static void ConfigureNpgsql(DbContextOptionsBuilder builder, string connectionString)
        {
            builder.UseLazyLoadingProxies()
                   .UseNpgsql(BuildResilientConnectionString(connectionString), npgsql =>
                   {
                       npgsql.EnableRetryOnFailure(
                           maxRetryCount: 3,
                           maxRetryDelay: TimeSpan.FromSeconds(10),
                           errorCodesToAdd: null);
                       npgsql.CommandTimeout(30);
                   });
        }

        // Teto de conexões por processo. O default do Npgsql (100) é maior que o
        // max_connections do cluster gerenciado, então o pool tenta abrir conexões
        // que o servidor não pode aceitar e o handshake estoura por timeout.
        // Pode ser sobrescrito pela própria connection string ("Maximum Pool Size=N").
        private const int DefaultMaxPoolSize = 10;


        private static string BuildResilientConnectionString(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return connectionString;

            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Timeout = 10,                    // falha rápido ao abrir conexão quando o banco está fora
                KeepAlive = 30,                  // detecta conexões TCP mortas
                ConnectionIdleLifetime = 60,     // fecha conexões ociosas
                ConnectionPruningInterval = 10,  // remove conexões mortas do pool periodicamente
            };

            if (!HasExplicitMaxPoolSize(connectionString))
            {
                builder.MaxPoolSize = DefaultMaxPoolSize;
            }

            // Sem conexões pré-abertas: o processo não segura slots do cluster ocioso.
            builder.MinPoolSize = 0;

            return builder.ConnectionString;
        }

        // Lê a connection string crua: o NpgsqlConnectionStringBuilder devolve o
        // default (100) para MaxPoolSize sem distinguir "ausente" de "definido como 100".
        private static bool HasExplicitMaxPoolSize(string connectionString)
        {
            foreach (var pair in connectionString.Split(';'))
            {
                var separator = pair.IndexOf('=');
                if (separator <= 0)
                    continue;

                // Npgsql ignora caixa e espaços no nome do keyword.
                var keyword = pair.Substring(0, separator).Replace(" ", string.Empty).Trim();
                if (keyword.Equals("MaximumPoolSize", StringComparison.OrdinalIgnoreCase) ||
                    keyword.Equals("MaxPoolSize", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static void injectDependency(Type serviceType, Type implementationType, IServiceCollection services, bool scoped = true)
        {
            if(scoped)
                services.AddScoped(serviceType, implementationType);
            else
                services.AddTransient(serviceType, implementationType);
        }
        public static void Configure(IServiceCollection services, ConfigurationParam config, IConfiguration configuration, bool scoped = true)
        {
            if (scoped)
                services.AddDbContext<MonexUpContext>(x => ConfigureNpgsql(x, config.ConnectionString));
            else
                services.AddDbContextFactory<MonexUpContext>(x => ConfigureNpgsql(x, config.ConnectionString));

            #region Infra
            injectDependency(typeof(MonexUpContext), typeof(MonexUpContext), services, scoped);
            injectDependency(typeof(IUnitOfWork), typeof(UnitOfWork), services, scoped);
            injectDependency(typeof(ILogCore), typeof(LogCore), services, scoped);
            #endregion

            #region Repository
            injectDependency(typeof(IInvoiceFeeRepository<IInvoiceFeeModel, IInvoiceFeeDomainFactory>), typeof(InvoiceFeeRepository), services, scoped);
            injectDependency(typeof(INetworkRepository<INetworkModel, INetworkDomainFactory>), typeof(NetworkRepository), services, scoped);
            injectDependency(typeof(INetworkInviteRepository<INetworkInviteModel, INetworkInviteDomainFactory>), typeof(NetworkInviteRepository), services, scoped);
            injectDependency(typeof(IUserRepository<IUserModel, IUserDomainFactory>), typeof(UserRepository), services, scoped);
            injectDependency(typeof(IOrderRepository<IOrderModel, IOrderDomainFactory>), typeof(OrderRepository), services, scoped);
            injectDependency(typeof(IOrderItemRepository<IOrderItemModel, IOrderItemDomainFactory>), typeof(OrderItemRepository), services, scoped);
            injectDependency(typeof(IProductLinkRepository<IProductLinkModel, IProductLinkDomainFactory>), typeof(ProductLinkRepository), services, scoped);
            injectDependency(typeof(IUserNetworkRepository<IUserNetworkModel, IUserNetworkDomainFactory>), typeof(UserNetworkRepository), services, scoped);
            injectDependency(typeof(IUserProfileRepository<IUserProfileModel, IUserProfileDomainFactory>), typeof(UserProfileRepository), services, scoped);
            #endregion

            #region Lofn
            injectDependency(typeof(ILofnStoreClient), typeof(DB.Infra.AppServices.LofnStoreClient), services, scoped);
            injectDependency(typeof(ILofnProductClient), typeof(DB.Infra.AppServices.LofnProductClient), services, scoped);
            #endregion

            #region Http
            // IHttpClientFactory (Lofn/ProxyPay clients) e HttpClient — antes vinham
            // registrados indiretamente pelo pacote de autenticação anterior.
            services.AddHttpClient();
            services.AddTransient(sp => sp.GetRequiredService<System.Net.Http.IHttpClientFactory>().CreateClient(string.Empty));
            #endregion

            #region Auth
            services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
            injectDependency(typeof(IJwtTokenAppService), typeof(DB.Infra.AppServices.JwtTokenAppService), services, scoped);
            injectDependency(typeof(IPasswordHashAppService), typeof(DB.Infra.AppServices.PasswordHashAppService), services, scoped);
            #endregion

            #region S3 (armazenamento de arquivos)
            services.AddOptions<S3Settings>()
                .Bind(configuration.GetSection(S3Settings.SECTION))
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<S3Settings>, S3SettingsValidator>();
            services.AddSingleton<IAmazonS3>(sp =>
            {
                var settings = sp.GetRequiredService<IOptions<S3Settings>>().Value;
                var s3Config = new AmazonS3Config
                {
                    ServiceURL = settings.ServiceUrl,
                    AuthenticationRegion = settings.Region,
                    ForcePathStyle = settings.ForcePathStyle,
                    Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
                    // Compatibilidade com Spaces/MinIO (checksums só quando a operação exigir)
                    RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                    ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
                };
                return new AmazonS3Client(new BasicAWSCredentials(settings.AccessKey, settings.SecretKey), s3Config);
            });
            injectDependency(typeof(IS3AppService), typeof(DB.Infra.AppServices.S3AppService), services, scoped);
            #endregion

            #region MailerSend (email)
            services.Configure<MailerSendSettings>(configuration.GetSection(MailerSendSettings.SECTION));
            services.AddHttpClient(DB.Infra.AppServices.MailerSendAppService.HTTP_CLIENT_NAME, (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<MailerSendSettings>>().Value;
                var apiUrl = string.IsNullOrWhiteSpace(settings.ApiUrl) ? MailerSendSettings.DEFAULT_API_URL : settings.ApiUrl.Trim();
                client.BaseAddress = new Uri(apiUrl.EndsWith('/') ? apiUrl : apiUrl + "/");
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
            });
            injectDependency(typeof(IMailerSendAppService), typeof(DB.Infra.AppServices.MailerSendAppService), services, scoped);
            #endregion

            #region ProxyPay
            services.Configure<MonexUp.Infra.Interfaces.AppServices.ProxyPaySetting>(configuration.GetSection("ProxyPay"));
            injectDependency(typeof(IProxyPayAppService), typeof(MonexUp.Infra.AppServices.ProxyPayAppService), services, scoped);
            injectDependency(typeof(IProxyPayClient), typeof(DB.Infra.AppServices.ProxyPayClient), services, scoped);
            #endregion

            #region Service
            injectDependency(typeof(IUserService), typeof(UserService), services, scoped);
            injectDependency(typeof(IAuthService), typeof(AuthService), services, scoped);
            injectDependency(typeof(INetworkService), typeof(NetworkService), services, scoped);
            injectDependency(typeof(IInviteTokenSigner), typeof(InviteTokenSigner), services, scoped);
            injectDependency(typeof(IInviteEmailService), typeof(InviteEmailService), services, scoped);
            injectDependency(typeof(INetworkImageService), typeof(NetworkImageService), services, scoped);
            injectDependency(typeof(IProfileService), typeof(ProfileService), services, scoped);
            injectDependency(typeof(IProductLinkService), typeof(ProductLinkService), services, scoped);
            injectDependency(typeof(ILofnStoreProvisioningService), typeof(LofnStoreProvisioningService), services, scoped);
            injectDependency(typeof(IOrderService), typeof(OrderService), services, scoped);
            injectDependency(typeof(ISubscriptionService), typeof(SubscriptionService), services, scoped);
            injectDependency(typeof(IProxyPayService), typeof(ProxyPayService), services, scoped);
            injectDependency(typeof(IBillingService), typeof(BillingService), services, scoped);
            injectDependency(typeof(IBillingFeeService), typeof(DB.Infra.Services.BillingFeeService), services, scoped);
            injectDependency(typeof(IBillingReconciliationService), typeof(DB.Infra.Services.BillingReconciliationService), services, scoped);
            #endregion

            #region Factory
            injectDependency(typeof(IInvoiceFeeDomainFactory), typeof(InvoiceFeeDomainFactory), services, scoped);
            injectDependency(typeof(INetworkDomainFactory), typeof(NetworkDomainFactory), services, scoped);
            injectDependency(typeof(INetworkInviteDomainFactory), typeof(NetworkInviteDomainFactory), services, scoped);
            injectDependency(typeof(IUserDomainFactory), typeof(UserDomainFactory), services, scoped);
            injectDependency(typeof(IOrderDomainFactory), typeof(OrderDomainFactory), services, scoped);
            injectDependency(typeof(IOrderItemDomainFactory), typeof(OrderItemDomainFactory), services, scoped);
            injectDependency(typeof(IProductLinkDomainFactory), typeof(ProductLinkDomainFactory), services, scoped);
            injectDependency(typeof(IUserNetworkDomainFactory), typeof(UserNetworkDomainFactory), services, scoped);
            injectDependency(typeof(IUserProfileDomainFactory), typeof(UserProfileDomainFactory), services, scoped);
            #endregion

            #region Validators
            services.AddScoped<IValidator<ProductLinkInsertInfo>, ProductLinkInsertInfoValidator>();
            services.AddScoped<IValidator<EnsureStoreRequest>, EnsureStoreRequestValidator>();
            services.AddScoped<IValidator<RegisterInfo>, RegisterInfoValidator>();
            services.AddScoped<IValidator<LoginInfo>, LoginInfoValidator>();
            services.AddScoped<IValidator<UserUpdateInfo>, UserUpdateInfoValidator>();
            services.AddScoped<IValidator<ChangePasswordInfo>, ChangePasswordInfoValidator>();
            #endregion
        }

        /// <summary>
        /// JWT Bearer próprio do MonexUp (skill dotnet-auth). Falha na subida se o secret
        /// tiver menos de 32 bytes ou a expiração não for positiva.
        /// </summary>
        public static void AddAuthenticationMonexUp(IServiceCollection services, IConfiguration configuration)
        {
            var jwt = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

            if (Encoding.UTF8.GetByteCount(jwt.Secret ?? string.Empty) < JwtSettings.MIN_SECRET_BYTES)
                throw new InvalidOperationException(
                    $"Jwt:Secret deve ter pelo menos {JwtSettings.MIN_SECRET_BYTES} bytes. Defina a variável Jwt__Secret.");
            if (jwt.ExpirationDays <= 0)
                throw new InvalidOperationException("Jwt:ExpirationDays deve ser maior que zero.");

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                        ClockSkew = TimeSpan.FromMinutes(1),
                        NameClaimType = "name",
                        RoleClaimType = "role"
                    };
                });
            services.AddAuthorization();

            // Rate limit por IP nos endpoints anônimos de autenticação (FR-012).
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(AUTH_RATE_LIMIT_POLICY, context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        }));
            });
        }

        public const string AUTH_RATE_LIMIT_POLICY = "auth";
    }
}
