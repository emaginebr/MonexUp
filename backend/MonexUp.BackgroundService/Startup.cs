using MonexUp.Application;
using NoChainSwapBackgroundService;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MonexUp.BackgroundService
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            var connectionString = Configuration.GetConnectionString("MonexUpContext");

            var config = new ConfigurationParam
            {
                ConnectionString = connectionString
            };
            // Escopado: a conciliação roda em um escopo por rodada, com um único DbContext (as transações da
            // aplicação de pagamentos dependem de repositórios e UnitOfWork compartilharem o contexto).
            Initializer.Configure(services, config, Configuration);
            services.AddHostedService<Service>();
            //services.AddHostedService<ServiceDaily>();
            
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            
        }
    }
}
