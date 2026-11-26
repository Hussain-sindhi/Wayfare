using Wayfare.Business.Constants;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.BackgroundJobs
{
    public class ApprovalEscalationJob(IServiceScopeFactory scopes, ILogger<ApprovalEscalationJob> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(Limits.EscalationJobStartDelaySeconds), stoppingToken);

                using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Limits.EscalationJobIntervalMinutes));
                do
                {
                    await RunOnceAsync(stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
        }

        private async Task RunOnceAsync(CancellationToken ct)
        {
            try
            {
                // The job is a singleton but our services are scoped, so make a scope per run.
                using var scope = scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IEscalationService>();
                var count = await service.EscalateOverdueStepsAsync(ct);
                if (count > 0) logger.LogInformation("Escalated {Count} overdue approval step(s).", count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed run must never kill the host. The next tick tries again.
                logger.LogError(ex, "Approval escalation run failed.");
            }
        }
    }
}
