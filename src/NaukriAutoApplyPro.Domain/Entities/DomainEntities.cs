using NaukriAutoApplyPro.Domain.Enums;

namespace NaukriAutoApplyPro.Domain.Entities;

public class UserPreferences
{
    public int Id { get; set; }
    public double MinExperienceYears { get; set; } = 9.0;
    public double MaxExperienceYears { get; set; } = 10.0;
    public string CurrentDesignation { get; set; } = "Senior Full Stack Developer";
    
    // Stored as semicolon or comma delimited
    public string PreferredDesignations { get; set; } = "Senior Full Stack Developer;Lead Full Stack Developer;Technical Lead;Senior .NET Developer;.NET Architect";
    public string PrimarySkills { get; set; } = "C#;.NET;.NET Core;ASP.NET Core;Web API";
    public string FrontendSkills { get; set; } = "Angular;React";
    public string CloudSkills { get; set; } = "Microsoft Azure";
    public string ArchitectureSkills { get; set; } = "Microservices;CQRS;Clean Architecture;Design Patterns;System Design";
    public string DatabaseSkills { get; set; } = "SQL Server;MongoDB;Redis";
    public string SecondarySkills { get; set; } = "Git;GitHub Actions;Docker;CI/CD";
    public string PreferredLocations { get; set; } = "Pune;Bangalore;Hyderabad;Remote India";
    
    public WorkMode WorkModePreference { get; set; } = WorkMode.Any;
    public decimal MinExpectedCtcLpa { get; set; } = 33.0m;
    public decimal MaxExpectedCtcLpa { get; set; } = 45.0m;
    public string EmploymentType { get; set; } = "Full Time, Permanent";
    public string PreferredCompanies { get; set; } = string.Empty;
    public string ExcludedCompanies { get; set; } = string.Empty;
    public int NoticePeriodDays { get; set; } = 30;
    public int MaxJobPostingAgeDays { get; set; } = 15;
    public double MinMatchingPercentage { get; set; } = 75.0;

    // Weights for scoring (TechnicalSkills 40%, Experience 20%, Designation 15%, Location 10%, Salary 10%, Other 5%)
    public double WeightTechnicalSkills { get; set; } = 0.40;
    public double WeightExperience { get; set; } = 0.20;
    public double WeightDesignation { get; set; } = 0.15;
    public double WeightLocation { get; set; } = 0.10;
    public double WeightSalary { get; set; } = 0.10;
    public double WeightOtherPreferences { get; set; } = 0.05;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ResumeProfile
{
    public int Id { get; set; }
    public string ProfileName { get; set; } = "Default Profile";
    public string OriginalFileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ExtractedText { get; set; } = string.Empty;
    public double YearsOfExperience { get; set; } = 9.5;
    public string CurrentDesignation { get; set; } = "Senior Full Stack Developer";
    public string PreviousDesignations { get; set; } = "Full Stack Engineer;Software Engineer";
    public string PreferredLocations { get; set; } = "Pune;Bangalore;Hyderabad";
    public string Education { get; set; } = "Bachelor of Engineering in Computer Science";
    public string Certifications { get; set; } = "Microsoft Certified: Azure Developer Associate";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ResumeSkill> Skills { get; set; } = new List<ResumeSkill>();
}

public class ResumeSkill
{
    public int Id { get; set; }
    public int ResumeProfileId { get; set; }
    public ResumeProfile ResumeProfile { get; set; } = null!;
    public string SkillName { get; set; } = string.Empty;
    public string Category { get; set; } = "Technical";
    public int YearsOfExperience { get; set; } = 5;
    public bool IsPrimary { get; set; } = true;
}

public class Job
{
    public int Id { get; set; }
    public string ExternalJobId { get; set; } = string.Empty; // Unique on Naukri
    public string JobTitle { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string ExperienceRange { get; set; } = string.Empty; // e.g., "8-12 Yrs"
    public double MinExperience { get; set; }
    public double MaxExperience { get; set; }
    public string SalaryRange { get; set; } = string.Empty; // e.g., "25-35 Lacs PA"
    public decimal MinSalaryLpa { get; set; }
    public decimal MaxSalaryLpa { get; set; }
    public string RequiredSkillsRaw { get; set; } = string.Empty;
    public string JobDescription { get; set; } = string.Empty;
    public string JobUrl { get; set; } = string.Empty;
    public DateTime? PostedDate { get; set; }
    public string JobSource { get; set; } = "Naukri";
    public DateTime DiscoveredDate { get; set; } = DateTime.UtcNow;
    public double MatchingScore { get; set; }
    public ApplicationStatus ApplicationStatus { get; set; } = ApplicationStatus.Discovered;
    public string StatusReason { get; set; } = string.Empty;

    public ICollection<JobSkill> Skills { get; set; } = new List<JobSkill>();
    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}

public class JobSkill
{
    public int Id { get; set; }
    public int JobId { get; set; }
    public Job Job { get; set; } = null!;
    public string SkillName { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = false;
}

public class JobApplication
{
    public int Id { get; set; }
    public int JobId { get; set; }
    public Job Job { get; set; } = null!;
    public int? ResumeProfileId { get; set; }
    public ResumeProfile? ResumeProfile { get; set; }
    public ApplicationMode Mode { get; set; } = ApplicationMode.SemiAutomatic;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.PendingApproval;
    public double MatchingScore { get; set; }
    public string AppliedNotes { get; set; } = string.Empty;
    public string? ConfirmationReference { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AppliedAt { get; set; }

    public ICollection<ApplicationHistory> Histories { get; set; } = new List<ApplicationHistory>();
}

public class ApplicationHistory
{
    public int Id { get; set; }
    public int JobApplicationId { get; set; }
    public JobApplication JobApplication { get; set; } = null!;
    public ApplicationStatus FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public class AutomationSettings
{
    public int Id { get; set; }
    public ApplicationMode Mode { get; set; } = ApplicationMode.SemiAutomatic;
    public int MaxApplicationsPerRun { get; set; } = 10;
    public int MaxApplicationsPerDay { get; set; } = 25;
    public double MinMatchingPercentage { get; set; } = 75.0;
    public string AllowedJobSources { get; set; } = "Naukri";
    public bool EnableWindowsStartup { get; set; } = false;
    public bool EnableDailyScheduler { get; set; } = true;
    public TimeSpan ScheduledTime { get; set; } = new TimeSpan(10, 0, 0); // 10:00 AM
    public string BrowserType { get; set; } = "Chromium"; // Chromium / Chrome
    public string BrowserExecutablePath { get; set; } = string.Empty;
    public string UserDataDir { get; set; } = string.Empty;
    public bool Headless { get; set; } = false;
    public bool RequireApprovalBeforeSubmission { get; set; } = true;
    public LogLevelType LogLevel { get; set; } = LogLevelType.Information;
    public string Theme { get; set; } = "Dark";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class AutomationRun
{
    public int Id { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public string TriggerSource { get; set; } = "Manual"; // Manual / Scheduled / WindowsStartup
    public int JobsDiscovered { get; set; }
    public int JobsMatched { get; set; }
    public int ApplicationsSubmitted { get; set; }
    public int DuplicatesSkipped { get; set; }
    public int FailuresCount { get; set; }
    public string Status { get; set; } = "Running"; // Running / Completed / Stopped / Failed
    public string ErrorMessage { get; set; } = string.Empty;
}

public class ExecutionLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public LogLevelType Level { get; set; } = LogLevelType.Information;
    public string Source { get; set; } = "System";
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }
}

