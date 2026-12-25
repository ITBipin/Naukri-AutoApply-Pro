using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NaukriAutoApplyPro.Data;
using NaukriAutoApplyPro.Data.Repositories;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using Xunit;

namespace NaukriAutoApplyPro.IntegrationTests;

public class DatabaseIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly NaukriDbContext _context;

    public DatabaseIntegrationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<NaukriDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new NaukriDbContext(options);
    }

    [Fact]
    public async Task InitializeAsync_ShouldCreateTablesAndSeedDefaults()
    {
        var initializer = new DatabaseInitializer(_context, NullLogger<DatabaseInitializer>.Instance);
        await initializer.InitializeAsync();

        var prefs = await _context.UserPreferences.FirstOrDefaultAsync();
        prefs.Should().NotBeNull();
        prefs!.CurrentDesignation.Should().Be("Senior Full Stack Developer");
        prefs.MinExpectedCtcLpa.Should().Be(33.0m);

        var resume = await _context.ResumeProfiles.Include(r => r.Skills).FirstOrDefaultAsync();
        resume.Should().NotBeNull();
        resume!.Skills.Should().NotBeEmpty();
        resume.Skills.Should().Contain(s => s.SkillName == "C#");

        var settings = await _context.AutomationSettings.FirstOrDefaultAsync();
        settings.Should().NotBeNull();
        settings!.Mode.Should().Be(ApplicationMode.SemiAutomatic);
    }

    [Fact]
    public async Task JobRepository_ShouldSaveAndRetrieveJob()
    {
        await _context.Database.EnsureCreatedAsync();
        var repo = new JobRepository(_context);

        var job = new Job
        {
            ExternalJobId = "JOB_INT_1",
            JobTitle = "Tech Lead - .NET Core",
            CompanyName = "Enterprise Solutions",
            Location = "Hyderabad",
            JobUrl = "https://naukri.com/job-int-1",
            MatchingScore = 88.5,
            ApplicationStatus = ApplicationStatus.Discovered
        };

        await repo.AddAsync(job);

        var retrieved = await repo.GetByExternalIdAsync("JOB_INT_1");
        retrieved.Should().NotBeNull();
        retrieved!.CompanyName.Should().Be("Enterprise Solutions");
        retrieved.MatchingScore.Should().Be(88.5);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}

