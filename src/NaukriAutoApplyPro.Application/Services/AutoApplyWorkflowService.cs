using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.BrowserAutomation;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;
using NaukriAutoApplyPro.JobMatching;

namespace NaukriAutoApplyPro.Application.Services;

public record AutomationRunSummary
{
    public int JobsDiscovered { get; set; }
    public int JobsMatched { get; set; }
    public int ApplicationsSubmitted { get; set; }
    public int DuplicatesSkipped { get; set; }
    public int RequireManualAction { get; set; }
    public int FailuresCount { get; set; }
    public string SummaryMessage { get; set; } = string.Empty;
}

public interface IAutoApplyWorkflowService
{
    Task<AutomationRunSummary> RunJobDiscoveryAndMatchingAsync(CancellationToken ct = default);
    Task<ApplicationSubmissionResult> ApplyToSingleJobAsync(int jobId, ApplicationMode mode, CancellationToken ct = default);
    Task<AutomationRunSummary> RunAutomaticApplicationCycleAsync(CancellationToken ct = default);
}

public class AutoApplyWorkflowService : IAutoApplyWorkflowService
{
    private readonly IJobSearchProvider _searchProvider;
    private readonly IJobMatchingService _matchingService;
    private readonly IJobApplicationService _applicationService;
    private readonly IDuplicateDetectionService _duplicateService;
    private readonly IJobRepository _jobRepo;
    private readonly IJobApplicationRepository _appRepo;
    private readonly IUserPreferencesRepository _prefRepo;
    private readonly IResumeProfileRepository _resumeRepo;
    private readonly IAutomationSettingsRepository _settingsRepo;
    private readonly IExecutionLogRepository _logRepo;
    private readonly ILogger<AutoApplyWorkflowService> _logger;

    public AutoApplyWorkflowService(
        IJobSearchProvider searchProvider,
        IJobMatchingService matchingService,
        IJobApplicationService applicationService,
        IDuplicateDetectionService duplicateService,
        IJobRepository jobRepo,
        IJobApplicationRepository appRepo,
        IUserPreferencesRepository prefRepo,
        IResumeProfileRepository resumeRepo,
        IAutomationSettingsRepository settingsRepo,
        IExecutionLogRepository logRepo,
        ILogger<AutoApplyWorkflowService> logger)
    {
        _searchProvider = searchProvider;
        _matchingService = matchingService;
        _applicationService = applicationService;
        _duplicateService = duplicateService;
        _jobRepo = jobRepo;
        _appRepo = appRepo;
        _prefRepo = prefRepo;
        _resumeRepo = resumeRepo;
        _settingsRepo = settingsRepo;
        _logRepo = logRepo;
        _logger = logger;
    }

    public async Task<AutomationRunSummary> RunJobDiscoveryAndMatchingAsync(CancellationToken ct = default)
    {
        var summary = new AutomationRunSummary();
        var prefs = await _prefRepo.GetPreferencesAsync(ct);
        var activeResume = await _resumeRepo.GetActiveProfileAsync(ct);

        if (activeResume == null)
        {
            summary.SummaryMessage = "No active resume profile configured. Please select or upload a resume.";
            _logger.LogWarning(summary.SummaryMessage);
            return summary;
        }

        // Clean keywords: replace special characters like C# with c-sharp or dotnet to create valid search URLs
        var rawKeyword = string.Join(" ", (prefs.PrimarySkills ?? "dotnet developer").Split(';').Take(2));
        var cleanKeywords = rawKeyword
            .Replace("C#", "dotnet", StringComparison.OrdinalIgnoreCase)
            .Replace(".NET", "dotnet", StringComparison.OrdinalIgnoreCase)
            .Replace(";", " ")
            .Trim();

        if (string.IsNullOrWhiteSpace(cleanKeywords)) cleanKeywords = "dotnet-developer";

        var criteria = new JobFilterCriteria
        {
            Keywords = cleanKeywords,
            Location = (prefs.PreferredLocations ?? "").Split(new[] { ';', ',' }).FirstOrDefault()?.Trim() ?? "pune",
            MinExperience = prefs.MinExperienceYears,
            MaxExperience = prefs.MaxExperienceYears,
            MinSalaryLpa = prefs.MinExpectedCtcLpa
        };

        var discoveredJobs = await _searchProvider.SearchJobsAsync(criteria, ct);
        summary.JobsDiscovered = discoveredJobs.Count;

        foreach (var job in discoveredJobs)
        {
            ct.ThrowIfCancellationRequested();

            var isDup = await _duplicateService.IsDuplicateJobAsync(job, ct);
            if (isDup)
            {
                summary.DuplicatesSkipped++;
                continue;
            }

            // Calculate match
            var matchResult = _matchingService.CalculateMatch(job, activeResume, prefs);
            job.MatchingScore = matchResult.OverallScore;
            job.ApplicationStatus = matchResult.IsEligible ? ApplicationStatus.Matched : ApplicationStatus.Skipped;
            job.StatusReason = matchResult.Explanation;

            await _jobRepo.AddAsync(job, ct);

            if (matchResult.IsEligible)
            {
                summary.JobsMatched++;

                // Create initial pending application record
                var app = new JobApplication
                {
                    JobId = job.Id,
                    ResumeProfileId = activeResume.Id,
                    MatchingScore = matchResult.OverallScore,
                    Status = ApplicationStatus.PendingApproval,
                    Mode = ApplicationMode.SemiAutomatic,
                    AppliedNotes = matchResult.Explanation,
                    CreatedAt = DateTime.UtcNow
                };

                await _appRepo.AddAsync(app, ct);
            }
        }

        summary.SummaryMessage = $"Discovered: {summary.JobsDiscovered}, Matched: {summary.JobsMatched}, Duplicates Skipped: {summary.DuplicatesSkipped}";
        await _logRepo.LogAsync(LogLevelType.Information, "Workflow", summary.SummaryMessage, null, ct);
        return summary;
    }

    public async Task<ApplicationSubmissionResult> ApplyToSingleJobAsync(int jobId, ApplicationMode mode, CancellationToken ct = default)
    {
        var job = await _jobRepo.GetByIdAsync(jobId, ct);
        if (job == null)
        {
            return new ApplicationSubmissionResult { Success = false, StatusReason = "Job not found." };
        }

        var activeResume = await _resumeRepo.GetActiveProfileAsync(ct);
        if (activeResume == null)
        {
            return new ApplicationSubmissionResult { Success = false, StatusReason = "No active resume profile." };
        }

        var app = await _appRepo.GetByJobIdAsync(jobId, ct);
        if (app == null)
        {
            app = new JobApplication
            {
                JobId = jobId,
                ResumeProfileId = activeResume.Id,
                MatchingScore = job.MatchingScore,
                Status = ApplicationStatus.Applying,
                Mode = mode,
                CreatedAt = DateTime.UtcNow
            };
            await _appRepo.AddAsync(app, ct);
        }
        else
        {
            app.Status = ApplicationStatus.Applying;
            await _appRepo.UpdateAsync(app, ct);
        }

        var result = await _applicationService.ApplyAsync(job, activeResume, mode, ct);

        if (result.Success)
        {
            app.Status = ApplicationStatus.Applied;
            app.AppliedAt = DateTime.UtcNow;
            app.ConfirmationReference = result.ConfirmationReference;
            job.ApplicationStatus = ApplicationStatus.Applied;
        }
        else if (result.RequiresManualAction)
        {
            app.Status = ApplicationStatus.RequiresManualAction;
            job.ApplicationStatus = ApplicationStatus.RequiresManualAction;
            job.StatusReason = result.StatusReason;
        }
        else
        {
            app.Status = ApplicationStatus.Failed;
            job.ApplicationStatus = ApplicationStatus.Failed;
            job.StatusReason = result.StatusReason;
        }

        await _appRepo.UpdateAsync(app, ct);
        await _jobRepo.UpdateAsync(job, ct);

        await _appRepo.AddHistoryAsync(new ApplicationHistory
        {
            JobApplicationId = app.Id,
            FromStatus = ApplicationStatus.Applying,
            ToStatus = app.Status,
            Reason = result.StatusReason,
            ChangedAt = DateTime.UtcNow
        }, ct);

        await _logRepo.LogAsync(
            result.Success ? LogLevelType.Information : LogLevelType.Warning,
            "Workflow",
            $"Job [{job.JobTitle} at {job.CompanyName}] application finished with status: {app.Status}. Reason: {result.StatusReason}",
            null, ct);

        return result;
    }

    public async Task<AutomationRunSummary> RunAutomaticApplicationCycleAsync(CancellationToken ct = default)
    {
        var summary = new AutomationRunSummary();
        var settings = await _settingsRepo.GetSettingsAsync(ct);
        var todayCount = await _appRepo.GetTodayApplicationCountAsync(ct);

        if (todayCount >= settings.MaxApplicationsPerDay)
        {
            summary.SummaryMessage = $"Daily application limit reached ({todayCount}/{settings.MaxApplicationsPerDay}). Stopping cycle.";
            _logger.LogInformation(summary.SummaryMessage);
            return summary;
        }

        // 1. Run discovery and matching
        var discoverySummary = await RunJobDiscoveryAndMatchingAsync(ct);
        summary.JobsDiscovered = discoverySummary.JobsDiscovered;
        summary.DuplicatesSkipped = discoverySummary.DuplicatesSkipped;
        summary.JobsMatched = discoverySummary.JobsMatched;

        if (settings.Mode != ApplicationMode.Automatic)
        {
            summary.SummaryMessage = "Mode is Semi-Automatic. Matched jobs queued for user approval.";
            return summary;
        }

        // 2. Fetch PendingApproval jobs
        var pendingApps = await _appRepo.GetApplicationsAsync(ApplicationStatus.PendingApproval, ct);
        int appliedThisRun = 0;

        foreach (var app in pendingApps)
        {
            if (appliedThisRun >= settings.MaxApplicationsPerRun) break;
            if (todayCount + appliedThisRun >= settings.MaxApplicationsPerDay) break;

            var result = await ApplyToSingleJobAsync(app.JobId, ApplicationMode.Automatic, ct);
            if (result.Success)
            {
                summary.ApplicationsSubmitted++;
                appliedThisRun++;
            }
            else if (result.RequiresManualAction)
            {
                summary.RequireManualAction++;
            }
            else
            {
                summary.FailuresCount++;
            }
        }

        summary.SummaryMessage = $"Automatic cycle finished: Discovered: {summary.JobsDiscovered}, Applied: {summary.ApplicationsSubmitted}, Manual Required: {summary.RequireManualAction}, Failures: {summary.FailuresCount}";
        await _logRepo.LogAsync(LogLevelType.Information, "AutoApply", summary.SummaryMessage, null, ct);
        return summary;
    }
}

