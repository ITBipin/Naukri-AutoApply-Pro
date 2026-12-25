using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Application.Services;
using NaukriAutoApplyPro.Domain.Enums;

namespace NaukriAutoApplyPro.Scheduler;

public class AutomationBackgroundWorker : BackgroundService
{
    private readonly IAutoApplyWorkflowService _workflowService;
    private readonly IAutomationSettingsRepository _settingsRepo;
    private readonly IExecutionLogRepository _logRepo;
    private readonly ILogger<AutomationBackgroundWorker> _logger;
    private static readonly SemaphoreSlim _executionLock = new(1, 1);

    public AutomationBackgroundWorker(
        IAutoApplyWorkflowService workflowService,
        IAutomationSettingsRepository settingsRepo,
        IExecutionLogRepository logRepo,
        ILogger<AutomationBackgroundWorker> logger)
    {
        _workflowService = workflowService;
        _settingsRepo = settingsRepo;
        _logRepo = logRepo;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Naukri AutoApply Background Worker initiated.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var settings = await _settingsRepo.GetSettingsAsync(stoppingToken);

                if (settings.EnableDailyScheduler)
                {
                    var now = DateTime.Now.TimeOfDay;
                    var scheduled = settings.ScheduledTime;
                    
                    // If within 1 minute of scheduled time and execution lock is free
                    if (Math.Abs((now - scheduled).TotalMinutes) < 1.0)
                    {
                        if (await _executionLock.WaitAsync(100, stoppingToken))
                        {
                            try
                            {
                                _logger.LogInformation("Scheduled time triggered! Executing automated workflow cycle...");
                                await _workflowService.RunAutomaticApplicationCycleAsync(stoppingToken);
                            }
                            finally
                            {
                                _executionLock.Release();
                            }

                            // Wait 70 seconds so it doesn't immediately fire again within the 1 minute window
                            await Task.Delay(TimeSpan.FromSeconds(70), stoppingToken);
                        }
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Unexpected error in scheduler background loop");
                await _logRepo.LogAsync(LogLevelType.Error, "Scheduler", "Scheduler error: " + ex.Message, ex.StackTrace, stoppingToken);
            }

            // Check every 30 seconds
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        _logger.LogInformation("Naukri AutoApply Background Worker terminated.");
    }
}

