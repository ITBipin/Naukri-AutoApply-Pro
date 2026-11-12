using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Domain.Entities;
using UglyToad.PdfPig;

namespace NaukriAutoApplyPro.Infrastructure.Resume;

public interface IResumeParserService
{
    Task<ResumeProfile> ParseResumeFileAsync(string filePath, string profileName, CancellationToken cancellationToken = default);
    Task<string> ExtractTextAsync(string filePath, CancellationToken cancellationToken = default);
    List<ResumeSkill> ExtractSkills(string text);
    double ExtractExperience(string text);
    string ExtractDesignation(string text);
    string ExtractEducation(string text);
}

public class ResumeParserService : IResumeParserService
{
    private readonly ILogger<ResumeParserService> _logger;

    private static readonly Dictionary<string, string> SkillTaxonomy = new(StringComparer.OrdinalIgnoreCase)
    {
        { "C#", "Language" },
        { "CSharp", "Language" },
        { ".NET", "Framework" },
        { ".NET Core", "Framework" },
        { "ASP.NET Core", "Framework" },
        { "ASP.NET", "Framework" },
        { "Web API", "Backend" },
        { "Angular", "Frontend" },
        { "React", "Frontend" },
        { "Vue.js", "Frontend" },
        { "TypeScript", "Language" },
        { "JavaScript", "Language" },
        { "HTML5", "Frontend" },
        { "CSS3", "Frontend" },
        { "Microsoft Azure", "Cloud" },
        { "Azure", "Cloud" },
        { "AWS", "Cloud" },
        { "GCP", "Cloud" },
        { "Microservices", "Architecture" },
        { "CQRS", "Architecture" },
        { "Clean Architecture", "Architecture" },
        { "Design Patterns", "Architecture" },
        { "System Design", "Architecture" },
        { "SQL Server", "Database" },
        { "MSSQL", "Database" },
        { "MongoDB", "Database" },
        { "PostgreSQL", "Database" },
        { "Redis", "Database" },
        { "Git", "DevOps" },
        { "GitHub Actions", "DevOps" },
        { "Docker", "DevOps" },
        { "Kubernetes", "DevOps" },
        { "CI/CD", "DevOps" },
        { "Kafka", "Messaging" },
        { "RabbitMQ", "Messaging" }
    };

    public ResumeParserService(ILogger<ResumeParserService> logger)
    {
        _logger = logger;
    }

    public async Task<ResumeProfile> ParseResumeFileAsync(string filePath, string profileName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Parsing resume file: {FilePath}", filePath);
        var text = await ExtractTextAsync(filePath, cancellationToken);

        var exp = ExtractExperience(text);
        var designation = ExtractDesignation(text);
        var education = ExtractEducation(text);
        var skills = ExtractSkills(text);

        var profile = new ResumeProfile
        {
            ProfileName = string.IsNullOrWhiteSpace(profileName) ? Path.GetFileNameWithoutExtension(filePath) : profileName,
            OriginalFileName = Path.GetFileName(filePath),
            FilePath = filePath,
            ExtractedText = text,
            YearsOfExperience = exp > 0 ? exp : 9.0,
            CurrentDesignation = !string.IsNullOrWhiteSpace(designation) ? designation : "Senior Full Stack Developer",
            Education = !string.IsNullOrWhiteSpace(education) ? education : "Bachelor of Engineering in Computer Science",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Skills = skills
        };

        return profile;
    }

    public async Task<string> ExtractTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".pdf")
            {
                using var document = PdfDocument.Open(filePath);
                var fullText = string.Join("\n", document.GetPages().Select(p => p.Text));
                return fullText;
            }
            else if (ext == ".docx")
            {
                using var wordDoc = WordprocessingDocument.Open(filePath, false);
                return wordDoc.MainDocumentPart?.Document.Body?.InnerText ?? string.Empty;
            }
            else if (ext == ".txt")
            {
                return File.ReadAllText(filePath);
            }
            throw new NotSupportedException($"File format {ext} is not supported. Use PDF, DOCX or TXT.");
        }, cancellationToken);
    }

    public List<ResumeSkill> ExtractSkills(string text)
    {
        var found = new List<ResumeSkill>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in SkillTaxonomy)
        {
            bool isMatch = false;
            if (entry.Key == "C#")
            {
                isMatch = Regex.IsMatch(text, @"(?:\bC#\b|\bC#(?=[\s,;.]|$)|CSharp)", RegexOptions.IgnoreCase);
            }
            else if (entry.Key == ".NET")
            {
                isMatch = Regex.IsMatch(text, @"(?:\b\.NET\b|\bdot\s*net\b)", RegexOptions.IgnoreCase);
            }
            else
            {
                var pattern = $@"\b{Regex.Escape(entry.Key)}\b";
                isMatch = Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);
            }

            if (isMatch)
            {
                var standardName = entry.Key.Equals("CSharp", StringComparison.OrdinalIgnoreCase) ? "C#" :
                                   entry.Key.Equals("MSSQL", StringComparison.OrdinalIgnoreCase) ? "SQL Server" :
                                   entry.Key.Equals("Azure", StringComparison.OrdinalIgnoreCase) ? "Microsoft Azure" :
                                   entry.Key;

                if (seen.Add(standardName))
                {
                    found.Add(new ResumeSkill
                    {
                        SkillName = standardName,
                        Category = entry.Value,
                        YearsOfExperience = 5,
                        IsPrimary = true
                    });
                }
            }
        }

        return found;
    }

    public double ExtractExperience(string text)
    {
        // Try match patterns like "9.5 years", "10+ years", "9 years of experience"
        var regex = new Regex(@"(\d+(\.\d+)?)\s*\+?\s*(years?|yrs?)\s*(of\s*experience)?", RegexOptions.IgnoreCase);
        var match = regex.Match(text);
        if (match.Success && double.TryParse(match.Groups[1].Value, out var exp))
        {
            return exp;
        }

        // Try match "Experience: 10 Years"
        var regex2 = new Regex(@"(?:Total Experience|Experience)[\s:]+(\d+(\.\d+)?)", RegexOptions.IgnoreCase);
        var match2 = regex2.Match(text);
        if (match2.Success && double.TryParse(match2.Groups[1].Value, out var exp2))
        {
            return exp2;
        }

        return 9.5; // reasonable fallback
    }

    public string ExtractDesignation(string text)
    {
        var designations = new[]
        {
            "Lead Full Stack Developer", "Senior Full Stack Developer", "Technical Lead", "Senior .NET Developer",
            "Lead .NET Developer", "Full Stack Developer", ".NET Architect", "Software Engineer", "Senior Software Engineer"
        };

        foreach (var des in designations)
        {
            if (Regex.IsMatch(text, $@"\b{Regex.Escape(des)}\b", RegexOptions.IgnoreCase))
            {
                return des;
            }
        }

        return "Senior Full Stack Developer";
    }

    public string ExtractEducation(string text)
    {
        var educations = new[]
        {
            "Bachelor of Engineering", "B.E.", "B.Tech", "Master of Computer Applications", "MCA",
            "Bachelor of Science in Computer Science", "B.Sc", "M.Tech"
        };

        foreach (var edu in educations)
        {
            if (Regex.IsMatch(text, $@"\b{Regex.Escape(edu)}\b", RegexOptions.IgnoreCase))
            {
                return edu;
            }
        }

        return "Bachelor of Engineering in Computer Science";
    }
}

