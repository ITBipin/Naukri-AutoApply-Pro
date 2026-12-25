using System.Collections.Generic;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.JobMatching;
using Xunit;

namespace NaukriAutoApplyPro.UnitTests;

public class JobMatchingTests
{
    private readonly JobMatchingService _matchingService;

    public JobMatchingTests()
    {
        _matchingService = new JobMatchingService(NullLogger<JobMatchingService>.Instance);
    }

    [Fact]
    public void CalculateMatch_ShouldScoreHigh_WhenSkillsAndExperienceAlign()
    {
        // Candidate profile
        var resume = new ResumeProfile
        {
            YearsOfExperience = 9.5,
            CurrentDesignation = "Senior Full Stack Developer",
            Skills = new List<ResumeSkill>
            {
                new() { SkillName = "C#" },
                new() { SkillName = ".NET" },
                new() { SkillName = "Angular" },
                new() { SkillName = "Microsoft Azure" },
                new() { SkillName = "Microservices" },
                new() { SkillName = "SQL Server" },
                new() { SkillName = "React" }
            }
        };

        var preferences = new UserPreferences
        {
            MinExperienceYears = 9.0,
            MaxExperienceYears = 10.0,
            PreferredDesignations = "Senior Full Stack Developer;Lead Full Stack Developer",
            PreferredLocations = "Pune;Bangalore;Remote India",
            MinExpectedCtcLpa = 33.0m,
            MinMatchingPercentage = 75.0,
            WeightTechnicalSkills = 0.40,
            WeightExperience = 0.20,
            WeightDesignation = 0.15,
            WeightLocation = 0.10,
            WeightSalary = 0.10,
            WeightOtherPreferences = 0.05
        };

        var job = new Job
        {
            JobTitle = "Senior Full Stack .NET Developer",
            CompanyName = "Global Technologies",
            Location = "Pune",
            MinExperience = 8.0,
            MaxExperience = 12.0,
            MinSalaryLpa = 30.0m,
            MaxSalaryLpa = 40.0m,
            Skills = new List<JobSkill>
            {
                new() { SkillName = "C#" },
                new() { SkillName = ".NET" },
                new() { SkillName = "Angular" },
                new() { SkillName = "Microsoft Azure" },
                new() { SkillName = "Microservices" },
                new() { SkillName = "SQL Server" }
            }
        };

        var result = _matchingService.CalculateMatch(job, resume, preferences);

        result.OverallScore.Should().BeGreaterThanOrEqualTo(90.0);
        result.IsEligible.Should().BeTrue();
        result.MeetsMandatorySkills.Should().BeTrue();
        result.MatchedSkills.Should().Contain("C#");
        result.MatchedSkills.Should().Contain("Microservices");
        result.MissingSkills.Should().BeEmpty();
    }

    [Fact]
    public void CalculateMatch_ShouldFailEligibility_WhenMandatorySkillIsMissing()
    {
        var resume = new ResumeProfile
        {
            YearsOfExperience = 9.0,
            Skills = new List<ResumeSkill>
            {
                new() { SkillName = "C#" },
                new() { SkillName = ".NET" }
            }
        };

        var preferences = new UserPreferences { MinMatchingPercentage = 75.0 };

        var job = new Job
        {
            JobTitle = "Python Machine Learning Lead",
            Location = "Bangalore",
            Skills = new List<JobSkill>
            {
                new() { SkillName = "Python", IsMandatory = true },
                new() { SkillName = "PyTorch", IsMandatory = true }
            }
        };

        var result = _matchingService.CalculateMatch(job, resume, preferences);

        result.MeetsMandatorySkills.Should().BeFalse();
        result.IsEligible.Should().BeFalse();
        result.MissingSkills.Should().Contain("Python");
    }
}

