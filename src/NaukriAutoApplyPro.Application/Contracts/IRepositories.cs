using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.Application.Contracts;

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Job?> GetByExternalIdAsync(string externalId, CancellationToken ct = default);
    Task<Job?> GetByUrlAsync(string jobUrl, CancellationToken ct = default);
    Task<IReadOnlyList<Job>> GetJobsAsync(JobFilterCriteria criteria, CancellationToken ct = default);
    Task<IReadOnlyList<Job>> GetMatchingJobsAsync(double minScore, CancellationToken ct = default);
    Task<bool> ExistsAsync(string externalId, string jobUrl, CancellationToken ct = default);
    Task AddAsync(Job job, CancellationToken ct = default);
    Task UpdateAsync(Job job, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
}

public interface IJobApplicationRepository
{
    Task<JobApplication?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<JobApplication?> GetByJobIdAsync(int jobId, CancellationToken ct = default);
    Task<IReadOnlyList<JobApplication>> GetApplicationsAsync(ApplicationStatus? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<JobApplication>> GetApplicationsByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<int> GetTodayApplicationCountAsync(CancellationToken ct = default);
    Task AddAsync(JobApplication application, CancellationToken ct = default);
    Task UpdateAsync(JobApplication application, CancellationToken ct = default);
    Task AddHistoryAsync(ApplicationHistory history, CancellationToken ct = default);
}

public interface IResumeProfileRepository
{
    Task<ResumeProfile?> GetActiveProfileAsync(CancellationToken ct = default);
    Task<ResumeProfile?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ResumeProfile>> GetAllProfilesAsync(CancellationToken ct = default);
    Task AddAsync(ResumeProfile profile, CancellationToken ct = default);
    Task UpdateAsync(ResumeProfile profile, CancellationToken ct = default);
    Task SetActiveAsync(int profileId, CancellationToken ct = default);
    Task DeleteAsync(int profileId, CancellationToken ct = default);
}

public interface IUserPreferencesRepository
{
    Task<UserPreferences> GetPreferencesAsync(CancellationToken ct = default);
    Task UpdatePreferencesAsync(UserPreferences preferences, CancellationToken ct = default);
}

public interface IAutomationSettingsRepository
{
    Task<AutomationSettings> GetSettingsAsync(CancellationToken ct = default);
    Task UpdateSettingsAsync(AutomationSettings settings, CancellationToken ct = default);
}

public interface IExecutionLogRepository
{
    Task LogAsync(LogLevelType level, string source, string message, string? exception = null, CancellationToken ct = default);
    Task<IReadOnlyList<ExecutionLog>> GetRecentLogsAsync(int count = 100, CancellationToken ct = default);
}
