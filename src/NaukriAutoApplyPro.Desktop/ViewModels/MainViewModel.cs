using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Application.Services;
using NaukriAutoApplyPro.BrowserAutomation;
using NaukriAutoApplyPro.Desktop.Common;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;
using NaukriAutoApplyPro.Infrastructure.Reporting;
using NaukriAutoApplyPro.Infrastructure.Resume;
using NaukriAutoApplyPro.Scheduler;

namespace NaukriAutoApplyPro.Desktop.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly IJobRepository _jobRepo;
    private readonly IJobApplicationRepository _appRepo;
    private readonly IUserPreferencesRepository _prefRepo;
    private readonly IResumeProfileRepository _resumeRepo;
    private readonly IAutomationSettingsRepository _settingsRepo;
    private readonly IAutoApplyWorkflowService _workflowService;
    private readonly IBrowserAutomationService _browserService;
    private readonly IResumeParserService _resumeParser;
    private readonly IReportingService _reportingService;
    private readonly ITaskSchedulerService _taskScheduler;
    private readonly IExecutionLogRepository _logRepo;
    private readonly ILogger<MainViewModel> _logger;

    // View Navigation
    private string _currentView = "Dashboard";
    public string CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    // Status bar info
    private string _statusMessage = "Ready";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private string _browserStatusText = "Disconnected";
    public string BrowserStatusText
    {
        get => _browserStatusText;
        set => SetProperty(ref _browserStatusText, value);
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    private bool _isAutomationRunning;
    public bool IsAutomationRunning
    {
        get => _isAutomationRunning;
        set => SetProperty(ref _isAutomationRunning, value);
    }

    // Dashboard Statistics
    private int _totalJobsFound;
    public int TotalJobsFound { get => _totalJobsFound; set => SetProperty(ref _totalJobsFound, value); }

    private int _matchingJobsCount;
    public int MatchingJobsCount { get => _matchingJobsCount; set => SetProperty(ref _matchingJobsCount, value); }

    private int _jobsAppliedCount;
    public int JobsAppliedCount { get => _jobsAppliedCount; set => SetProperty(ref _jobsAppliedCount, value); }

    private int _pendingApplicationsCount;
    public int PendingApplicationsCount { get => _pendingApplicationsCount; set => SetProperty(ref _pendingApplicationsCount, value); }

    private int _failedApplicationsCount;
    public int FailedApplicationsCount { get => _failedApplicationsCount; set => SetProperty(ref _failedApplicationsCount, value); }

    private int _duplicateJobsSkipped;
    public int DuplicateJobsSkipped { get => _duplicateJobsSkipped; set => SetProperty(ref _duplicateJobsSkipped, value); }

    private double _averageMatchingScore;
    public double AverageMatchingScore { get => _averageMatchingScore; set => SetProperty(ref _averageMatchingScore, value); }

    // Collections
    public ObservableCollection<Job> JobsList { get; } = new();
    public ObservableCollection<JobApplication> MatchingApplicationsList { get; } = new();
    public ObservableCollection<JobApplication> AppliedApplicationsList { get; } = new();
    public ObservableCollection<ResumeProfile> ResumeProfilesList { get; } = new();
    public ObservableCollection<ExecutionLog> ExecutionLogsList { get; } = new();

    // Selected items
    private Job? _selectedJob;
    public Job? SelectedJob { get => _selectedJob; set => SetProperty(ref _selectedJob, value); }

    private JobApplication? _selectedApplication;
    public JobApplication? SelectedApplication { get => _selectedApplication; set => SetProperty(ref _selectedApplication, value); }

    // User Preferences & Settings
    private UserPreferences _userPreferences = new();
    public UserPreferences UserPreferences { get => _userPreferences; set => SetProperty(ref _userPreferences, value); }

    private AutomationSettings _automationSettings = new();
    public AutomationSettings AutomationSettings { get => _automationSettings; set => SetProperty(ref _automationSettings, value); }

    // Search input
    private string _searchKeywords = "C# .NET Lead";
    public string SearchKeywords { get => _searchKeywords; set => SetProperty(ref _searchKeywords, value); }

    private string _searchLocation = "Pune";
    public string SearchLocation { get => _searchLocation; set => SetProperty(ref _searchLocation, value); }

    // Commands
    public ICommand NavigateCommand { get; }
    public ICommand RefreshDashboardCommand { get; }
    public ICommand StartAutomationCommand { get; }
    public ICommand StopAutomationCommand { get; }
    public ICommand SearchJobsNowCommand { get; }
    public ICommand LaunchBrowserCommand { get; }
    public ICommand ApproveAndApplyCommand { get; }
    public ICommand SavePreferencesCommand { get; }
    public ICommand SaveSettingsCommand { get; }
    public ICommand UploadResumeCommand { get; }
    public ICommand ExportReportCsvCommand { get; }

    public MainViewModel(
        IJobRepository jobRepo,
        IJobApplicationRepository appRepo,
        IUserPreferencesRepository prefRepo,
        IResumeProfileRepository resumeRepo,
        IAutomationSettingsRepository settingsRepo,
        IAutoApplyWorkflowService workflowService,
        IBrowserAutomationService browserService,
        IResumeParserService resumeParser,
        IReportingService reportingService,
        ITaskSchedulerService taskScheduler,
        IExecutionLogRepository logRepo,
        ILogger<MainViewModel> logger)
    {
        _jobRepo = jobRepo;
        _appRepo = appRepo;
        _prefRepo = prefRepo;
        _resumeRepo = resumeRepo;
        _settingsRepo = settingsRepo;
        _workflowService = workflowService;
        _browserService = browserService;
        _resumeParser = resumeParser;
        _reportingService = reportingService;
        _taskScheduler = taskScheduler;
        _logRepo = logRepo;
        _logger = logger;

        NavigateCommand = new RelayCommand(p => CurrentView = p?.ToString() ?? "Dashboard");
        RefreshDashboardCommand = new AsyncRelayCommand(LoadDashboardDataAsync);
        StartAutomationCommand = new AsyncRelayCommand(StartAutomationAsync);
        StopAutomationCommand = new RelayCommand(StopAutomation);
        SearchJobsNowCommand = new AsyncRelayCommand(SearchJobsNowAsync);
        LaunchBrowserCommand = new AsyncRelayCommand(LaunchBrowserAsync);
        ApproveAndApplyCommand = new AsyncRelayCommand(ApproveAndApplySelectedAsync);
        SavePreferencesCommand = new AsyncRelayCommand(SavePreferencesAsync);
        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        UploadResumeCommand = new AsyncRelayCommand(UploadResumeAsync);
        ExportReportCsvCommand = new AsyncRelayCommand(ExportReportCsvAsync);
    }

    public async Task InitializeAsync()
    {
        IsLoading = true;
        StatusMessage = "Loading user settings and dashboard...";

        try
        {
            UserPreferences = await _prefRepo.GetPreferencesAsync();
            AutomationSettings = await _settingsRepo.GetSettingsAsync();

            await LoadDashboardDataAsync();
            await LoadResumesAsync();
            await LoadLogsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during initialization");
            StatusMessage = "Error initializing application";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task LoadDashboardDataAsync()
    {
        IsLoading = true;
        StatusMessage = "Refreshing data...";

        try
        {
            TotalJobsFound = await _jobRepo.CountAsync();
            var allApps = await _appRepo.GetApplicationsAsync();

            MatchingJobsCount = allApps.Count(a => a.Status == ApplicationStatus.PendingApproval || a.Status == ApplicationStatus.Matched);
            JobsAppliedCount = allApps.Count(a => a.Status == ApplicationStatus.Applied);
            PendingApplicationsCount = allApps.Count(a => a.Status == ApplicationStatus.PendingApproval);
            FailedApplicationsCount = allApps.Count(a => a.Status == ApplicationStatus.Failed);
            DuplicateJobsSkipped = allApps.Count(a => a.Status == ApplicationStatus.Duplicate || a.Status == ApplicationStatus.Skipped);

            AverageMatchingScore = allApps.Count > 0 ? Math.Round(allApps.Average(a => a.MatchingScore), 1) : 0.0;

            // Load Jobs List
            var jobs = await _jobRepo.GetJobsAsync(new JobFilterCriteria { PageSize = 100 });
            JobsList.Clear();
            foreach (var j in jobs) JobsList.Add(j);

            // Load Matching Applications
            MatchingApplicationsList.Clear();
            foreach (var a in allApps.Where(x => x.Status == ApplicationStatus.PendingApproval))
                MatchingApplicationsList.Add(a);

            // Load Applied Applications
            AppliedApplicationsList.Clear();
            foreach (var a in allApps.Where(x => x.Status == ApplicationStatus.Applied))
                AppliedApplicationsList.Add(a);

            StatusMessage = "Dashboard updated.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load dashboard data");
            StatusMessage = "Failed to load dashboard data";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task StartAutomationAsync()
    {
        IsAutomationRunning = true;
        StatusMessage = "Running automation cycle...";

        try
        {
            var summary = await _workflowService.RunAutomaticApplicationCycleAsync();
            StatusMessage = summary.SummaryMessage;
            await LoadDashboardDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Automation cycle encountered an error");
            StatusMessage = $"Automation error: {ex.Message}";
        }
        finally
        {
            IsAutomationRunning = false;
        }
    }

    private void StopAutomation()
    {
        IsAutomationRunning = false;
        StatusMessage = "Automation stopped by user.";
    }

    private async Task SearchJobsNowAsync()
    {
        IsLoading = true;
        StatusMessage = "Searching jobs on Naukri...";

        try
        {
            var summary = await _workflowService.RunJobDiscoveryAndMatchingAsync();
            StatusMessage = summary.SummaryMessage;
            await LoadDashboardDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while searching jobs");
            StatusMessage = $"Search error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LaunchBrowserAsync()
    {
        IsLoading = true;
        StatusMessage = "Opening Chrome for Naukri...";

        try
        {
            var success = await _browserService.LaunchAsync(headless: false);
            if (success)
            {
                await _browserService.NavigateToNaukriLoginAsync();
                BrowserStatusText = "Connected / Login Page Open";
                StatusMessage = "Chrome opened. Please log in to your Naukri account.";
            }
            else
            {
                BrowserStatusText = "Launch Failed";
                StatusMessage = "Could not launch Chrome.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Browser launch failed");
            StatusMessage = $"Browser error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ApproveAndApplySelectedAsync()
    {
        // Support applying from either selected job in the Jobs table or selected application
        int? targetJobId = SelectedApplication?.JobId ?? SelectedJob?.Id;
        string? targetTitle = SelectedApplication?.Job?.JobTitle ?? SelectedJob?.JobTitle;

        if (!targetJobId.HasValue || targetJobId.Value <= 0)
        {
            StatusMessage = "Please click on a job in the list to select it first, then click 'Approve Selected'.";
            return;
        }

        IsLoading = true;
        StatusMessage = $"Submitting application for {targetTitle}...";

        try
        {
            var result = await _workflowService.ApplyToSingleJobAsync(targetJobId.Value, ApplicationMode.SemiAutomatic);
            StatusMessage = result.StatusReason;
            await LoadDashboardDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting application");
            StatusMessage = $"Application error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task SavePreferencesAsync()
    {
        IsLoading = true;
        StatusMessage = "Saving preferences...";

        try
        {
            await _prefRepo.UpdatePreferencesAsync(UserPreferences);
            StatusMessage = "Preferences saved successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save preferences");
            StatusMessage = "Failed to save preferences";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task SaveSettingsAsync()
    {
        IsLoading = true;
        StatusMessage = "Saving settings...";

        try
        {
            await _settingsRepo.UpdateSettingsAsync(AutomationSettings);

            // Configure Windows Scheduled Task if enabled
            if (AutomationSettings.EnableDailyScheduler)
            {
                var exePath = Environment.ProcessPath ?? "NaukriAutoApplyPro.exe";
                _taskScheduler.RegisterDailyTask("NaukriAutoApplyProDaily", AutomationSettings.ScheduledTime, exePath);
            }
            else
            {
                _taskScheduler.UnregisterTask("NaukriAutoApplyProDaily");
            }

            StatusMessage = "Settings and scheduler saved successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
            StatusMessage = "Failed to save settings";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task UploadResumeAsync()
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Resume Files (*.pdf;*.docx;*.txt)|*.pdf;*.docx;*.txt|All Files (*.*)|*.*",
            Title = "Select Resume File"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            IsLoading = true;
            StatusMessage = "Parsing resume...";

            try
            {
                var profile = await _resumeParser.ParseResumeFileAsync(openFileDialog.FileName, Path.GetFileNameWithoutExtension(openFileDialog.FileName));
                profile.IsActive = true;
                await _resumeRepo.AddAsync(profile);
                await LoadResumesAsync();
                StatusMessage = $"Resume parsed successfully: {profile.ProfileName} ({profile.Skills.Count} skills found)";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing resume");
                StatusMessage = $"Error uploading resume: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }

    private async Task LoadResumesAsync()
    {
        var profiles = await _resumeRepo.GetAllProfilesAsync();
        ResumeProfilesList.Clear();
        foreach (var p in profiles) ResumeProfilesList.Add(p);
    }

    private async Task LoadLogsAsync()
    {
        var logs = await _logRepo.GetRecentLogsAsync(200);
        ExecutionLogsList.Clear();
        foreach (var l in logs) ExecutionLogsList.Add(l);
    }

    private async Task ExportReportCsvAsync()
    {
        var saveFileDialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"Naukri_Applications_Report_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            IsLoading = true;
            try
            {
                var csvBytes = await _reportingService.ExportApplicationsCsvAsync(DateTime.UtcNow.AddMonths(-1), DateTime.UtcNow);
                await File.WriteAllBytesAsync(saveFileDialog.FileName, csvBytes);
                StatusMessage = $"Report exported successfully to {saveFileDialog.FileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting CSV");
                StatusMessage = $"Failed to export report: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
