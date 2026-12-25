using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace NaukriAutoApplyPro.Scheduler;

public interface ITaskSchedulerService
{
    bool IsTaskRegistered(string taskName);
    bool RegisterDailyTask(string taskName, TimeSpan runTime, string executablePath);
    bool UnregisterTask(string taskName);
    bool RunTaskNow(string taskName);
}

public class WindowsTaskSchedulerService : ITaskSchedulerService
{
    private readonly ILogger<WindowsTaskSchedulerService> _logger;

    public WindowsTaskSchedulerService(ILogger<WindowsTaskSchedulerService> logger)
    {
        _logger = logger;
    }

    public bool IsTaskRegistered(string taskName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = $"/query /tn \"{taskName}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(3000);
            return process?.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking Windows Task Scheduler for task {TaskName}", taskName);
            return false;
        }
    }

    public bool RegisterDailyTask(string taskName, TimeSpan runTime, string executablePath)
    {
        try
        {
            var timeString = runTime.ToString(@"hh\:mm");
            var args = $"/create /f /tn \"{taskName}\" /tr \"\\\"{executablePath}\\\" --scheduled\" /sc daily /st {timeString} /rl limited";

            _logger.LogInformation("Creating Windows Scheduled Task: schtasks.exe {Args}", args);

            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
            return process?.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register Windows Scheduled Task {TaskName}", taskName);
            return false;
        }
    }

    public bool UnregisterTask(string taskName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = $"/delete /f /tn \"{taskName}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
            return process?.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unregister Windows Scheduled Task {TaskName}", taskName);
            return false;
        }
    }

    public bool RunTaskNow(string taskName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = $"/run /tn \"{taskName}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
            return process?.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run Windows Scheduled Task {TaskName}", taskName);
            return false;
        }
    }
}

