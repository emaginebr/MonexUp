using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Services;
using NCrontab;

namespace NoChainSwapBackgroundService
{
    /// <summary>
    /// Worker agendado: a cada 10 minutos concilia os pagamentos com o provedor (rede de segurança do webhook).
    /// A primeira rodada acontece 1 minuto depois da subida.
    /// </summary>
    public class Service : BackgroundService
    {
        public const string RECONCILIATION_CRON = "*/10 * * * *";
        private static readonly TimeSpan FirstRunDelay = TimeSpan.FromMinutes(1);

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<Service> _logger;
        private readonly CrontabSchedule _schedule;
        private DateTime _nextRun;

        public Service(IServiceProvider serviceProvider, ILogger<Service> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _schedule = CrontabSchedule.Parse(RECONCILIATION_CRON);
            _nextRun = DateTime.UtcNow + FirstRunDelay;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Background service started: payment reconciliation first run at {FirstRun:u}, then {Cron}.",
                _nextRun, RECONCILIATION_CRON);
            while (!stoppingToken.IsCancellationRequested)
            {
                if (DateTime.UtcNow >= _nextRun)
                {
                    await RunReconciliationAsync(stoppingToken);
                    _nextRun = _schedule.GetNextOccurrence(DateTime.UtcNow);
                }
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    _logger.LogInformation("Background service stopping.");
                }
            }
        }

        private async Task RunReconciliationAsync(CancellationToken ct)
        {
            try
            {
                // Um escopo por rodada: contexto do banco e transações valem só para esta rodada.
                using var scope = _serviceProvider.CreateScope();
                var reconciler = scope.ServiceProvider.GetRequiredService<IPaymentReconciliationService>();
                await reconciler.RunAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                _logger.LogInformation("Payment reconciliation cancelled (stopping).");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment reconciliation tick failed.");
            }
        }
    }
}
