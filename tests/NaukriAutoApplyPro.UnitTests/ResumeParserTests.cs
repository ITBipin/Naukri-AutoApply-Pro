using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NaukriAutoApplyPro.Infrastructure.Resume;
using Xunit;

namespace NaukriAutoApplyPro.UnitTests;

public class ResumeParserTests
{
    private readonly ResumeParserService _parser;

    public ResumeParserTests()
    {
        _parser = new ResumeParserService(NullLogger<ResumeParserService>.Instance);
    }

    [Fact]
    public void ExtractSkills_ShouldDetectTechnicalSkillsAccurately()
    {
        var sampleText = @"
            Senior Full Stack Developer with experience in C#, .NET, .NET Core, ASP.NET Core, Web API,
            Angular, React, Microsoft Azure, Microservices, Clean Architecture, SQL Server, Redis, and Docker.
        ";

        var skills = _parser.ExtractSkills(sampleText);

        skills.Should().NotBeEmpty();
        var skillNames = skills.Select(s => s.SkillName).ToList();

        skillNames.Should().Contain("C#");
        skillNames.Should().Contain(".NET Core");
        skillNames.Should().Contain("Angular");
        skillNames.Should().Contain("Microsoft Azure");
        skillNames.Should().Contain("Microservices");
        skillNames.Should().Contain("SQL Server");
    }

    [Theory]
    [InlineData("Total Experience: 9.5 Years in software engineering", 9.5)]
    [InlineData("Senior developer with 10+ years of experience", 10.0)]
    [InlineData("8 yrs experience in .NET Development", 8.0)]
    public void ExtractExperience_ShouldParseYearsCorrectly(string input, double expectedYears)
    {
        var exp = _parser.ExtractExperience(input);
        exp.Should().Be(expectedYears);
    }

    [Fact]
    public void ExtractDesignation_ShouldIdentifyTargetRole()
    {
        var input = "John Doe - Lead Full Stack Developer at Tech Corp";
        var designation = _parser.ExtractDesignation(input);
        designation.Should().Be("Lead Full Stack Developer");
    }
}

