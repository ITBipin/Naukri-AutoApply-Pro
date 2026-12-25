using System.Globalization;
using CsvHelper;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;

namespace NaukriAutoApplyPro.Infrastructure.Reporting;

public record ReportSummaryDto
{
    public int TotalApplications { get; init; }
    public int SuccessfulApplications { get; init; }
    public int PendingApplications { get; init; }
    public int FailedApplications { get; init; }
    public double SuccessRate { get; init; }
    public Dictionary<string, int> ApplicationsByCompany { get; init; } = new();
    public Dictionary<string, int> ApplicationsByLocation { get; init; } = new();
    public Dictionary<string, int> ApplicationsByDate { get; init; } = new();
    public Dictionary<string, int> TopSkillsRequested { get; init; } = new();
}

public interface IReportingService
{
    Task<ReportSummaryDto> GenerateReportAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<byte[]> ExportApplicationsCsvAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

public class ReportingService : IReportingService
{
    private readonly IJobApplicationRepository _applicationRepo;
    private readonly IJobRepository _jobRepo;
    private readonly ILogger<ReportingService> _logger;

    public ReportingService(
        IJobApplicationRepository applicationRepo,
        IJobRepository jobRepo,
        ILogger<ReportingService> logger)
    {
        _applicationRepo = applicationRepo;
        _jobRepo = jobRepo;
        _logger = logger;
    }

    public async Task<ReportSummaryDto> GenerateReportAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var applications = await _applicationRepo.GetApplicationsByDateRangeAsync(from, to, ct);
        var total = applications.Count;
        var successful = applications.Count(a => a.Status == ApplicationStatus.Applied);
        var pending = applications.Count(a => a.Status == ApplicationStatus.PendingApproval || a.Status == ApplicationStatus.Applying);
        var failed = applications.Count(a => a.Status == ApplicationStatus.Failed);
        var successRate = total > 0 ? (double)successful / total * 100.0 : 0.0;

        var byCompany = applications
            .GroupBy(a => a.Job?.CompanyName ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Count());

        var byLocation = applications
            .GroupBy(a => a.Job?.Location ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Count());

        var byDate = applications
            .GroupBy(a => a.CreatedAt.ToString("yyyy-MM-dd"))
            .ToDictionary(g => g.Key, g => g.Count());

        return new ReportSummaryDto
        {
            TotalApplications = total,
            SuccessfulApplications = successful,
            PendingApplications = pending,
            FailedApplications = failed,
            SuccessRate = Math.Round(successRate, 1),
            ApplicationsByCompany = byCompany,
            ApplicationsByLocation = byLocation,
            ApplicationsByDate = byDate
        };
    }

    public async Task<byte[]> ExportApplicationsCsvAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var applications = await _applicationRepo.GetApplicationsByDateRangeAsync(from, to, ct);

        using var memoryStream = new MemoryStream();
        using (var writer = new StreamWriter(memoryStream, leaveOpen: true))
        {
            // Write standard RFC 4180 CSV header and rows
            await writer.WriteLineAsync("ApplicationId,JobTitle,CompanyName,Location,Salary,MatchingScore,Status,CreatedAt,AppliedAt,Notes");

            foreach (var a in applications)
            {
                var line = $"{a.Id},\"{EscapeCsv(a.Job?.JobTitle)}\",\"{EscapeCsv(a.Job?.CompanyName)}\",\"{EscapeCsv(a.Job?.Location)}\",\"{EscapeCsv(a.Job?.SalaryRange)}\",{a.MatchingScore},\"{a.Status}\",\"{a.CreatedAt:s}\",\"{a.AppliedAt?.ToString("s")}\",\"{EscapeCsv(a.AppliedNotes)}\"";
                await writer.WriteLineAsync(line.AsMemory(), ct);
            }

            await writer.FlushAsync(ct);
        }

        return memoryStream.ToArray();
    }

    private static string EscapeCsv(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
    }
}
