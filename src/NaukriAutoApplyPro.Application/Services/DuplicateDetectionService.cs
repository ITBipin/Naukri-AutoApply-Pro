using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.Application.Services;

public interface IDuplicateDetectionService
{
    Task<bool> IsDuplicateJobAsync(Job job, CancellationToken ct = default);
    Task<bool> HasAppliedAsync(int jobId, CancellationToken ct = default);
}

public class DuplicateDetectionService : IDuplicateDetectionService
{
    private readonly IJobRepository _jobRepo;
    private readonly IJobApplicationRepository _appRepo;
    private readonly ILogger<DuplicateDetectionService> _logger;

    public DuplicateDetectionService(
        IJobRepository jobRepo,
        IJobApplicationRepository appRepo,
        ILogger<DuplicateDetectionService> logger)
    {
        _jobRepo = jobRepo;
        _appRepo = appRepo;
        _logger = logger;
    }

    public async Task<bool> IsDuplicateJobAsync(Job job, CancellationToken ct = default)
    {
        // 1. Check external Job ID and exact Job URL
        if (await _jobRepo.ExistsAsync(job.ExternalJobId, job.JobUrl, ct))
        {
            _logger.LogInformation("Job duplicate detected by ExternalJobId ({Id}) or URL ({Url})", job.ExternalJobId, job.JobUrl);
            return true;
        }

        // 2. Check title and company match across recent applications
        var existingApps = await _appRepo.GetApplicationsAsync(ct: ct);
        var companyAndTitleMatch = existingApps.Any(a => 
            a.Job != null &&
            string.Equals(a.Job.CompanyName, job.CompanyName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(a.Job.JobTitle, job.JobTitle, StringComparison.OrdinalIgnoreCase));

        if (companyAndTitleMatch)
        {
            _logger.LogInformation("Duplicate detected by matching CompanyName ({Company}) and Title ({Title})", job.CompanyName, job.JobTitle);
            return true;
        }

        return false;
    }

    public async Task<bool> HasAppliedAsync(int jobId, CancellationToken ct = default)
    {
        var existing = await _appRepo.GetByJobIdAsync(jobId, ct);
        return existing != null && (existing.Status == ApplicationStatus.Applied || existing.Status == ApplicationStatus.Applying);
    }
}

