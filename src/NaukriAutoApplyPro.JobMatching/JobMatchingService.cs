using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.JobMatching;

public interface IJobMatchingService
{
    JobMatchResult CalculateMatch(Job job, ResumeProfile resume, UserPreferences preferences);
}

public class JobMatchingService : IJobMatchingService
{
    private readonly ILogger<JobMatchingService> _logger;

    private static readonly Dictionary<string, string[]> RelatedSkillsMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".NET", new[] { ".NET Core", "ASP.NET Core", "C#", ".NET 5", ".NET 6", ".NET 8", ".NET 10" } },
        { "C#", new[] { ".NET", "CSharp", "ASP.NET" } },
        { "Angular", new[] { "TypeScript", "JavaScript", "FrontEnd", "Single Page Applications", "RxJS" } },
        { "React", new[] { "Redux", "JavaScript", "TypeScript", "Next.js" } },
        { "Microsoft Azure", new[] { "Azure", "Cloud", "Azure Functions", "Azure DevOps" } },
        { "SQL Server", new[] { "MSSQL", "T-SQL", "Relational Database", "RDBMS" } },
        { "Microservices", new[] { "Distributed Systems", "Docker", "REST", "API Gateway" } },
        { "Clean Architecture", new[] { "Domain Driven Design", "DDD", "SOLID", "CQRS" } }
    };

    public JobMatchingService(ILogger<JobMatchingService> logger)
    {
        _logger = logger;
    }

    public JobMatchResult CalculateMatch(Job job, ResumeProfile resume, UserPreferences preferences)
    {
        // 1. Technical Skills Score (Weight default 40%)
        var (skillsScore, matchedSkills, missingSkills, mandatoryPassed) = EvaluateSkills(job, resume, preferences);

        // 2. Experience Score (Weight default 20%)
        var expScore = EvaluateExperience(job, resume, preferences);

        // 3. Designation Relevance (Weight default 15%)
        var designationScore = EvaluateDesignation(job, resume, preferences);

        // 4. Location Score (Weight default 10%)
        var locationScore = EvaluateLocation(job, preferences);

        // 5. Salary Score (Weight default 10%)
        var salaryScore = EvaluateSalary(job, preferences);

        // 6. Other Preferences Score (Weight default 5%)
        var otherScore = EvaluateOtherPreferences(job, preferences);

        // Weighted total
        var totalWeight = preferences.WeightTechnicalSkills + preferences.WeightExperience +
                          preferences.WeightDesignation + preferences.WeightLocation +
                          preferences.WeightSalary + preferences.WeightOtherPreferences;

        if (totalWeight <= 0) totalWeight = 1.0;

        var weightedSum = (skillsScore * preferences.WeightTechnicalSkills) +
                          (expScore * preferences.WeightExperience) +
                          (designationScore * preferences.WeightDesignation) +
                          (locationScore * preferences.WeightLocation) +
                          (salaryScore * preferences.WeightSalary) +
                          (otherScore * preferences.WeightOtherPreferences);

        var overallPercentage = Math.Round((weightedSum / totalWeight), 1);

        var isEligible = overallPercentage >= preferences.MinMatchingPercentage && mandatoryPassed;

        var explanation = $"Skills: {skillsScore:F0}%, Exp: {expScore:F0}%, Desig: {designationScore:F0}%, Loc: {locationScore:F0}%, Sal: {salaryScore:F0}%. " +
                          (isEligible ? "Candidate meets eligibility criteria." : "Does not meet minimum matching threshold or mandatory skills.");

        return new JobMatchResult
        {
            JobId = job.Id,
            JobTitle = job.JobTitle,
            CompanyName = job.CompanyName,
            OverallScore = overallPercentage,
            TechnicalSkillsScore = skillsScore,
            ExperienceScore = expScore,
            DesignationScore = designationScore,
            LocationScore = locationScore,
            SalaryScore = salaryScore,
            OtherPreferencesScore = otherScore,
            MatchedSkills = matchedSkills,
            MissingSkills = missingSkills,
            MeetsMandatorySkills = mandatoryPassed,
            IsEligible = isEligible,
            Explanation = explanation
        };
    }

    private (double score, List<string> matched, List<string> missing, bool mandatoryPassed) EvaluateSkills(
        Job job, ResumeProfile resume, UserPreferences preferences)
    {
        var jobSkills = job.Skills.Select(s => s.SkillName.Trim()).ToList();
        if (jobSkills.Count == 0 && !string.IsNullOrWhiteSpace(job.RequiredSkillsRaw))
        {
            jobSkills = job.RequiredSkillsRaw.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                                           .Select(s => s.Trim()).ToList();
        }

        if (jobSkills.Count == 0)
        {
            return (80.0, new List<string>(), new List<string>(), true);
        }

        var candidateSkills = new HashSet<string>(resume.Skills.Select(s => s.SkillName.Trim()), StringComparer.OrdinalIgnoreCase);

        // Also add primary/secondary skills from preferences if not already present
        var prefSkills = $"{preferences.PrimarySkills};{preferences.FrontendSkills};{preferences.CloudSkills};{preferences.ArchitectureSkills};{preferences.DatabaseSkills};{preferences.SecondarySkills}"
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim());
        foreach (var ps in prefSkills)
        {
            candidateSkills.Add(ps);
        }

        var matched = new List<string>();
        var missing = new List<string>();
        var mandatoryPassed = true;

        foreach (var reqSkill in jobSkills)
        {
            if (candidateSkills.Contains(reqSkill))
            {
                matched.Add(reqSkill);
            }
            else
            {
                // Check related skill matching
                bool hasRelated = false;
                if (RelatedSkillsMap.TryGetValue(reqSkill, out var relatives))
                {
                    if (relatives.Any(r => candidateSkills.Contains(r)))
                    {
                        hasRelated = true;
                        matched.Add($"{reqSkill} (Related)");
                    }
                }

                if (!hasRelated)
                {
                    missing.Add(reqSkill);
                    // Check if job marked this skill mandatory
                    var jobSkillEntity = job.Skills.FirstOrDefault(s => s.SkillName.Equals(reqSkill, StringComparison.OrdinalIgnoreCase));
                    if (jobSkillEntity != null && jobSkillEntity.IsMandatory)
                    {
                        mandatoryPassed = false;
                    }
                }
            }
        }

        double score = (double)matched.Count / jobSkills.Count * 100.0;
        return (Math.Min(100.0, score), matched, missing, mandatoryPassed);
    }

    private double EvaluateExperience(Job job, ResumeProfile resume, UserPreferences preferences)
    {
        var candidateExp = resume.YearsOfExperience > 0 ? resume.YearsOfExperience : preferences.MinExperienceYears;

        // If job has explicit min/max experience
        if (job.MinExperience > 0 || job.MaxExperience > 0)
        {
            if (candidateExp >= job.MinExperience && (job.MaxExperience == 0 || candidateExp <= job.MaxExperience + 2))
            {
                return 100.0;
            }
            if (candidateExp < job.MinExperience)
            {
                var diff = job.MinExperience - candidateExp;
                return Math.Max(0, 100.0 - (diff * 25.0));
            }
            if (candidateExp > job.MaxExperience && job.MaxExperience > 0)
            {
                var diff = candidateExp - job.MaxExperience;
                return Math.Max(50.0, 100.0 - (diff * 15.0)); // Overqualified slightly discounted
            }
        }

        return 90.0;
    }

    private double EvaluateDesignation(Job job, ResumeProfile resume, UserPreferences preferences)
    {
        var preferredDesignations = (preferences.PreferredDesignations ?? "")
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(d => d.Trim().ToLower())
            .ToList();

        if (preferredDesignations.Count == 0) return 90.0;

        var jobTitle = job.JobTitle.ToLower();

        // Exact match
        if (preferredDesignations.Any(d => jobTitle.Contains(d) || d.Contains(jobTitle)))
        {
            return 100.0;
        }

        // Keyword overlap
        var titleWords = jobTitle.Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries);
        int matchedWords = preferredDesignations.Max(d =>
        {
            var targetWords = d.Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries);
            return titleWords.Count(tw => targetWords.Contains(tw));
        });

        if (matchedWords >= 2) return 85.0;
        if (matchedWords >= 1) return 70.0;

        return 40.0;
    }

    private double EvaluateLocation(Job job, UserPreferences preferences)
    {
        if (string.IsNullOrWhiteSpace(job.Location)) return 80.0;

        var preferredLocations = (preferences.PreferredLocations ?? "")
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim().ToLower())
            .ToList();

        if (preferredLocations.Count == 0) return 100.0;

        var jobLoc = job.Location.ToLower();

        if (jobLoc.Contains("remote") || jobLoc.Contains("work from home") || jobLoc.Contains("wfh"))
        {
            if (preferredLocations.Any(p => p.Contains("remote"))) return 100.0;
        }

        foreach (var pref in preferredLocations)
        {
            if (jobLoc.Contains(pref) || pref.Contains(jobLoc))
            {
                return 100.0;
            }
        }

        return 30.0;
    }

    private double EvaluateSalary(Job job, UserPreferences preferences)
    {
        if (job.MaxSalaryLpa <= 0 && job.MinSalaryLpa <= 0)
        {
            // Salary not disclosed, typical on Naukri, give neutral 80%
            return 80.0;
        }

        var expectedCtc = preferences.MinExpectedCtcLpa;
        if (expectedCtc <= 0) return 100.0;

        if (job.MaxSalaryLpa >= expectedCtc)
        {
            return 100.0;
        }

        if (job.MaxSalaryLpa > 0 && job.MaxSalaryLpa < expectedCtc)
        {
            var deficit = expectedCtc - job.MaxSalaryLpa;
            if (deficit <= 3.0m) return 75.0;
            if (deficit <= 6.0m) return 50.0;
            return 20.0;
        }

        return 80.0;
    }

    private double EvaluateOtherPreferences(Job job, UserPreferences preferences)
    {
        // Check excluded companies
        if (!string.IsNullOrWhiteSpace(preferences.ExcludedCompanies))
        {
            var excluded = preferences.ExcludedCompanies.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim().ToLower());
            if (excluded.Any(e => job.CompanyName.ToLower().Contains(e)))
            {
                return 0.0; // Zero if company is excluded
            }
        }

        // Check preferred companies
        if (!string.IsNullOrWhiteSpace(preferences.PreferredCompanies))
        {
            var preferred = preferences.PreferredCompanies.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim().ToLower());
            if (preferred.Any(p => job.CompanyName.ToLower().Contains(p)))
            {
                return 100.0;
            }
        }

        return 85.0;
    }
}

