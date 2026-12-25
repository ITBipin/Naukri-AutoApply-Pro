using NaukriAutoApplyPro.Domain.Entities;

namespace NaukriAutoApplyPro.Domain.Models;

public record JobMatchResult
{
    public int JobId { get; init; }
    public string JobTitle { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public double OverallScore { get; init; }
    public double TechnicalSkillsScore { get; init; }
    public double ExperienceScore { get; init; }
    public double DesignationScore { get; init; }
    public double LocationScore { get; init; }
    public double SalaryScore { get; init; }
    public double OtherPreferencesScore { get; init; }
    
    public IReadOnlyList<string> MatchedSkills { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> MissingSkills { get; init; } = Array.Empty<string>();
    public bool MeetsMandatorySkills { get; init; }
    public bool IsEligible { get; init; }
    public string Explanation { get; init; } = string.Empty;
}

public record JobFilterCriteria
{
    public string Keywords { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public double? MinExperience { get; init; }
    public double? MaxExperience { get; init; }
    public decimal? MinSalaryLpa { get; init; }
    public int? MaxAgeDays { get; init; }
    public int PageIndex { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record ApplicationSubmissionResult
{
    public bool Success { get; init; }
    public bool RequiresManualAction { get; init; }
    public string StatusReason { get; init; } = string.Empty;
    public string? ConfirmationReference { get; init; }
    public string? ScreenshotPath { get; init; }
}

public record BrowserStateInfo
{
    public bool IsRunning { get; init; }
    public bool IsLoggedIn { get; init; }
    public string CurrentUrl { get; init; } = string.Empty;
    public string StatusMessage { get; init; } = string.Empty;
}

