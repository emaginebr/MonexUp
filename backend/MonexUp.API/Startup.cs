using MonexUp.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mime;
using System.Text.Json;
using System.Threading.Tasks;

namespace MonexUp.API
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
            Initializer.Configure(services, config, Configuration);
            Initializer.AddAuthenticationMonexUp(services, Configuration);
            services.AddControllers();
            services.AddHealthChecks()
                .AddCheck<HealthChecks.DbHealthCheck>("database", tags: new[] { "ready" });
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { 
                    Title = "MonexUp.API", 
                    Version = "v1" 
                });
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Informe apenas o token JWT (POST /Auth/login)."
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        Array.Empty<string>()
                    }
                });
            });
            services.AddCors(o => o.AddPolicy("MyPolicy", builder =>
            {
                builder.AllowAnyOrigin()
                       .AllowAnyMethod()
                       .AllowAnyHeader();
            }));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // Em produção o ingress encaminha https://monexup.com/api/* sem rewrite; o prefixo vira
            // PathBase e as rotas continuam /Auth, /Network... (sem prefixo também funciona: local/probes).
            app.UsePathBase("/api");

            if (env.IsDevelopment() || env.EnvironmentName == "Docker")
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger(c =>
                {
                    c.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi2_0;
                });
                app.UseSwaggerUI(c => {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MonexUp.API v1");
                    //c.RoutePrefix = string.Empty;
                });
            }


            // Liveness: só indica que o processo está vivo. NÃO depende do banco,
            // para que uma queda de DB não dispare reinício do container.
            app.UseHealthChecks("/",
                new HealthCheckOptions()
                {
                    Predicate = _ => false,
                    ResponseWriter = async (context, report) =>
                    {
                        var result = JsonSerializer.Serialize(
                            new
                            {
                                currentTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                                statusApplication = report.Status.ToString(),
                            });

                        context.Response.ContentType = MediaTypeNames.Application.Json;
                        await context.Response.WriteAsync(result);
                    }
                });

            // Readiness: reflete o estado do banco (para proxy/LB decidir rotear tráfego).
            app.UseHealthChecks("/health/ready",
                new HealthCheckOptions()
                {
                    Predicate = check => check.Tags.Contains("ready"),
                    ResponseWriter = async (context, report) =>
                    {
                        var result = JsonSerializer.Serialize(
                            new
                            {
                                currentTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                                statusApplication = report.Status.ToString(),
                            });

                        context.Response.ContentType = MediaTypeNames.Application.Json;
                        await context.Response.WriteAsync(result);
                    }
                });

            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (MonexUp.Domain.Exceptions.MonexUpException ex) when (!context.Response.HasStarted)
                {
                    // Erros de negócio esperados (401/400/409/503): sem stack trace no log de erro.
                    var logger = context.RequestServices.GetRequiredService<ILogger<Startup>>();
                    logger.LogInformation("Business error {Status} on {Method} {Path}: {Message}",
                        ex.StatusCode, context.Request.Method, context.Request.Path, ex.Message);

                    context.Response.Clear();
                    context.Response.StatusCode = ex.StatusCode;
                    context.Response.ContentType = MediaTypeNames.Application.Json;
                    await context.Response.WriteAsync(JsonSerializer.Serialize(new
                    {
                        sucesso = false,
                        mensagem = ex.Message,
                        erros = ex.Errors
                    }));
                }
                catch (MonexUp.DTO.Storage.S3StorageException ex) when (!context.Response.HasStarted)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Startup>>();
                    logger.LogError(ex, "Storage failure on {Method} {Path}", context.Request.Method, context.Request.Path);

                    context.Response.Clear();
                    context.Response.StatusCode = 503;
                    context.Response.ContentType = MediaTypeNames.Application.Json;
                    await context.Response.WriteAsync(JsonSerializer.Serialize(new
                    {
                        sucesso = false,
                        mensagem = "Armazenamento de arquivos indisponível."
                    }));
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Startup>>();
                    logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);

                    if (context.Response.HasStarted)
                    {
                        throw;
                    }

                    context.Response.Clear();
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = MediaTypeNames.Application.Json;
                    var payload = JsonSerializer.Serialize(new
                    {
                        sucesso = false,
                        mensagemErro = ex.Message
                    });
                    await context.Response.WriteAsync(payload);
                }
            });

            app.UseRouting();
            app.UseCors("MyPolicy");

            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();


            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
