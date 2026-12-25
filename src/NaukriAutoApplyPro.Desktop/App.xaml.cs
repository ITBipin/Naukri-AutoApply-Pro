using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Application.Services;
using NaukriAutoApplyPro.BrowserAutomation;
using NaukriAutoApplyPro.Data;
using NaukriAutoApplyPro.Data.Repositories;
using NaukriAutoApplyPro.Desktop.ViewModels;
using NaukriAutoApplyPro.Infrastructure.Reporting;
using NaukriAutoApplyPro.Infrastructure.Resume;
using NaukriAutoApplyPro.Infrastructure.Security;
using NaukriAutoApplyPro.JobMatching;
using NaukriAutoApplyPro.Scheduler;
using Serilog;

namespace NaukriAutoApplyPro.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var localAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NaukriAutoApplyPro");
        var dbPath = Path.Combine(localAppData, "Data", "naukri.db");
        var logDir = Path.Combine(localAppData, "Logs");

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(logDir, "naukri-autoapply-.log"), rollingInterval: RollingInterval.Day)
            .CreateLogger();

        try
        {
            _host = Host.CreateDefaultBuilder(e.Args)
                .UseSerilog()
                .ConfigureServices((context, services) =>
                {
                    // DbContext
                    services.AddDbContext<NaukriDbContext>(options =>
                        options.UseSqlite($"Data Source={dbPath}"));

                    services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

                    // Repositories
                    services.AddScoped<IJobRepository, JobRepository>();
                    services.AddScoped<IJobApplicationRepository, JobApplicationRepository>();
                    services.AddScoped<IResumeProfileRepository, ResumeProfileRepository>();
                    services.AddScoped<IUserPreferencesRepository, UserPreferencesRepository>();
                    services.AddScoped<IAutomationSettingsRepository, AutomationSettingsRepository>();
                    services.AddScoped<IExecutionLogRepository, ExecutionLogRepository>();

                    // Infrastructure & Services
                    services.AddSingleton<ISecureCredentialStorage, DpapiCredentialStorage>();
                    services.AddScoped<IResumeParserService, ResumeParserService>();
                    services.AddScoped<IReportingService, ReportingService>();
                    services.AddScoped<IJobMatchingService, JobMatchingService>();
                    services.AddSingleton<IBrowserAutomationService, PlaywrightBrowserAutomationService>();
                    services.AddScoped<IJobSearchProvider, NaukriJobSearchProvider>();
                    services.AddScoped<IJobApplicationService, PlaywrightJobApplicationService>();
                    services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
                    services.AddScoped<IAutoApplyWorkflowService, AutoApplyWorkflowService>();
                    services.AddSingleton<ITaskSchedulerService, WindowsTaskSchedulerService>();

                    // Scheduler Worker
                    services.AddHostedService<AutomationBackgroundWorker>();

                    // ViewModels & Views
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            _host.Start();

            // Run database initialization and seeds
            using (var scope = _host.Services.CreateScope())
            {
                var dbInitializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
                dbInitializer.InitializeAsync().GetAwaiter().GetResult();
            }

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            var mainViewModel = _host.Services.GetRequiredService<MainViewModel>();
            mainWindow.DataContext = mainViewModel;
            this.MainWindow = mainWindow;
            mainWindow.Show();

            _ = Task.Run(async () =>
            {
                await mainViewModel.InitializeAsync();
            });
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application startup failed.");
            MessageBox.Show($"Startup error: {ex.Message}\n{ex.StackTrace}", "Naukri AutoApply Pro Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
