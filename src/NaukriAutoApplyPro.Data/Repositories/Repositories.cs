using Microsoft.EntityFrameworkCore;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Data;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.Data.Repositories;

public class JobRepository : IJobRepository
{
    private readonly NaukriDbContext _context;

    public JobRepository(NaukriDbContext context) => _context = context;

    public async Task<Job?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _context.Jobs
            .Include(j => j.Skills)
            .Include(j => j.Applications)
            .FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task<Job?> GetByExternalIdAsync(string externalId, CancellationToken ct = default) =>
        await _context.Jobs
            .Include(j => j.Skills)
            .FirstOrDefaultAsync(j => j.ExternalJobId == externalId, ct);

    public async Task<Job?> GetByUrlAsync(string jobUrl, CancellationToken ct = default) =>
        await _context.Jobs
            .Include(j => j.Skills)
            .FirstOrDefaultAsync(j => j.JobUrl == jobUrl, ct);

    public async Task<IReadOnlyList<Job>> GetJobsAsync(JobFilterCriteria criteria, CancellationToken ct = default)
    {
        var query = _context.Jobs.Include(j => j.Skills).AsQueryable();

        if (!string.IsNullOrWhiteSpace(criteria.Keywords))
        {
            var kw = criteria.Keywords.ToLower();
            query = query.Where(j => j.JobTitle.ToLower().Contains(kw) ||
                                     j.RequiredSkillsRaw.ToLower().Contains(kw) ||
                                     j.JobDescription.ToLower().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Location))
        {
            var loc = criteria.Location.ToLower();
            query = query.Where(j => j.Location.ToLower().Contains(loc));
        }

        if (criteria.MinExperience.HasValue)
        {
            query = query.Where(j => j.MinExperience <= criteria.MinExperience.Value);
        }

        if (criteria.MinSalaryLpa.HasValue)
        {
            query = query.Where(j => j.MaxSalaryLpa >= criteria.MinSalaryLpa.Value || j.MaxSalaryLpa == 0);
        }

        return await query.OrderByDescending(j => j.DiscoveredDate)
            .Skip((criteria.PageIndex - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Job>> GetMatchingJobsAsync(double minScore, CancellationToken ct = default) =>
        await _context.Jobs
            .Include(j => j.Skills)
            .Where(j => j.MatchingScore >= minScore)
            .OrderByDescending(j => j.MatchingScore)
            .ToListAsync(ct);

    public async Task<bool> ExistsAsync(string externalId, string jobUrl, CancellationToken ct = default)
    {
        if (!string.IsNullOrEmpty(externalId) && await _context.Jobs.AnyAsync(j => j.ExternalJobId == externalId, ct))
            return true;
        if (!string.IsNullOrEmpty(jobUrl) && await _context.Jobs.AnyAsync(j => j.JobUrl == jobUrl, ct))
            return true;

        return false;
    }

    public async Task AddAsync(Job job, CancellationToken ct = default)
    {
        await _context.Jobs.AddAsync(job, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Job job, CancellationToken ct = default)
    {
        _context.Jobs.Update(job);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<int> CountAsync(CancellationToken ct = default) =>
        await _context.Jobs.CountAsync(ct);
}

public class JobApplicationRepository : IJobApplicationRepository
{
    private readonly NaukriDbContext _context;

    public JobApplicationRepository(NaukriDbContext context) => _context = context;

    public async Task<JobApplication?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _context.JobApplications
            .Include(ja => ja.Job)
            .Include(ja => ja.Histories)
            .FirstOrDefaultAsync(ja => ja.Id == id, ct);

    public async Task<JobApplication?> GetByJobIdAsync(int jobId, CancellationToken ct = default) =>
        await _context.JobApplications
            .Include(ja => ja.Job)
            .Include(ja => ja.Histories)
            .FirstOrDefaultAsync(ja => ja.JobId == jobId, ct);

    public async Task<IReadOnlyList<JobApplication>> GetApplicationsAsync(ApplicationStatus? status = null, CancellationToken ct = default)
    {
        var query = _context.JobApplications.Include(ja => ja.Job).AsQueryable();
        if (status.HasValue)
        {
            query = query.Where(ja => ja.Status == status.Value);
        }
        return await query.OrderByDescending(ja => ja.CreatedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<JobApplication>> GetApplicationsByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        await _context.JobApplications
            .Include(ja => ja.Job)
            .Where(ja => ja.CreatedAt >= from && ja.CreatedAt <= to)
            .OrderByDescending(ja => ja.CreatedAt)
            .ToListAsync(ct);

    public async Task<int> GetTodayApplicationCountAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        return await _context.JobApplications
            .CountAsync(ja => ja.Status == ApplicationStatus.Applied && ja.AppliedAt.HasValue && ja.AppliedAt.Value.Date == today, ct);
    }

    public async Task AddAsync(JobApplication application, CancellationToken ct = default)
    {
        await _context.JobApplications.AddAsync(application, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(JobApplication application, CancellationToken ct = default)
    {
        _context.JobApplications.Update(application);
        await _context.SaveChangesAsync(ct);
    }

    public async Task AddHistoryAsync(ApplicationHistory history, CancellationToken ct = default)
    {
        await _context.ApplicationHistories.AddAsync(history, ct);
        await _context.SaveChangesAsync(ct);
    }
}

public class ResumeProfileRepository : IResumeProfileRepository
{
    private readonly NaukriDbContext _context;

    public ResumeProfileRepository(NaukriDbContext context) => _context = context;

    public async Task<ResumeProfile?> GetActiveProfileAsync(CancellationToken ct = default) =>
        await _context.ResumeProfiles
            .Include(r => r.Skills)
            .FirstOrDefaultAsync(r => r.IsActive, ct);

    public async Task<ResumeProfile?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _context.ResumeProfiles
            .Include(r => r.Skills)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<ResumeProfile>> GetAllProfilesAsync(CancellationToken ct = default) =>
        await _context.ResumeProfiles
            .Include(r => r.Skills)
            .OrderByDescending(r => r.IsActive)
            .ThenByDescending(r => r.UpdatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(ResumeProfile profile, CancellationToken ct = default)
    {
        if (profile.IsActive)
        {
            var others = await _context.ResumeProfiles.Where(r => r.IsActive).ToListAsync(ct);
            foreach (var o in others) o.IsActive = false;
        }

        await _context.ResumeProfiles.AddAsync(profile, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ResumeProfile profile, CancellationToken ct = default)
    {
        _context.ResumeProfiles.Update(profile);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SetActiveAsync(int profileId, CancellationToken ct = default)
    {
        var all = await _context.ResumeProfiles.ToListAsync(ct);
        foreach (var p in all)
        {
            p.IsActive = (p.Id == profileId);
        }
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int profileId, CancellationToken ct = default)
    {
        var p = await _context.ResumeProfiles.FindAsync(new object[] { profileId }, ct);
        if (p != null)
        {
            _context.ResumeProfiles.Remove(p);
            await _context.SaveChangesAsync(ct);
        }
    }
}

public class UserPreferencesRepository : IUserPreferencesRepository
{
    private readonly NaukriDbContext _context;

    public UserPreferencesRepository(NaukriDbContext context) => _context = context;

    public async Task<UserPreferences> GetPreferencesAsync(CancellationToken ct = default)
    {
        var pref = await _context.UserPreferences.FirstOrDefaultAsync(ct);
        if (pref == null)
        {
            pref = new UserPreferences();
            await _context.UserPreferences.AddAsync(pref, ct);
            await _context.SaveChangesAsync(ct);
        }
        return pref;
    }

    public async Task UpdatePreferencesAsync(UserPreferences preferences, CancellationToken ct = default)
    {
        preferences.UpdatedAt = DateTime.UtcNow;
        _context.UserPreferences.Update(preferences);
        await _context.SaveChangesAsync(ct);
    }
}

public class AutomationSettingsRepository : IAutomationSettingsRepository
{
    private readonly NaukriDbContext _context;

    public AutomationSettingsRepository(NaukriDbContext context) => _context = context;

    public async Task<AutomationSettings> GetSettingsAsync(CancellationToken ct = default)
    {
        var settings = await _context.AutomationSettings.FirstOrDefaultAsync(ct);
        if (settings == null)
        {
            settings = new AutomationSettings();
            await _context.AutomationSettings.AddAsync(settings, ct);
            await _context.SaveChangesAsync(ct);
        }
        return settings;
    }

    public async Task UpdateSettingsAsync(AutomationSettings settings, CancellationToken ct = default)
    {
        settings.UpdatedAt = DateTime.UtcNow;
        _context.AutomationSettings.Update(settings);
        await _context.SaveChangesAsync(ct);
    }
}

public class ExecutionLogRepository : IExecutionLogRepository
{
    private readonly NaukriDbContext _context;

    public ExecutionLogRepository(NaukriDbContext context) => _context = context;

    public async Task LogAsync(LogLevelType level, string source, string message, string? exception = null, CancellationToken ct = default)
    {
        var log = new ExecutionLog
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Source = source,
            Message = message,
            Exception = exception
        };
        await _context.ExecutionLogs.AddAsync(log, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ExecutionLog>> GetRecentLogsAsync(int count = 100, CancellationToken ct = default) =>
        await _context.ExecutionLogs
            .OrderByDescending(l => l.Timestamp)
            .Take(count)
            .ToListAsync(ct);
}

