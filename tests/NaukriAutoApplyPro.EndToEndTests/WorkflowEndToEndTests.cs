using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Application.Services;
using NaukriAutoApplyPro.BrowserAutomation;
using NaukriAutoApplyPro.Data;
using NaukriAutoApplyPro.Data.Repositories;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;
using NaukriAutoApplyPro.JobMatching;
using Xunit;

namespace NaukriAutoApplyPro.EndToEndTests;

public class WorkflowEndToEndTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly NaukriDbContext _context;

    public WorkflowEndToEndTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<NaukriDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new NaukriDbContext(options);
    }

    [Fact]
    public async Task CompleteSemiAutomaticWorkflow_ShouldDiscoverMatchAndApply()
    {
        // 1. Initialize Database
        var dbInit = new DatabaseInitializer(_context, NullLogger<DatabaseInitializer>.Instance);
        await dbInit.InitializeAsync();

        var jobRepo = new JobRepository(_context);
        var appRepo = new JobApplicationRepository(_context);
        var resumeRepo = new ResumeProfileRepository(_context);
        var prefRepo = new UserPreferencesRepository(_context);
        var settingsRepo = new AutomationSettingsRepository(_context);
        var logRepo = new ExecutionLogRepository(_context);

        var matchingService = new JobMatchingService(NullLogger<JobMatchingService>.Instance);
        var duplicateService = new DuplicateDetectionService(jobRepo, appRepo, NullLogger<DuplicateDetectionService>.Instance);

        // 2. Mock Search Provider returning valid .NET Lead jobs
        var mockSearchProvider = new Mock<IJobSearchProvider>();
        mockSearchProvider.Setup(p => p.SearchJobsAsync(It.IsAny<JobFilterCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Job>
            {
                new()
                {
                    ExternalJobId = "E2E_JOB_101",
                    JobTitle = "Senior Full Stack .NET Lead",
                    CompanyName = "TopTier Tech",
                    Location = "Pune",
                    ExperienceRange = "9-12 Yrs",
                    MinExperience = 9,
                    MaxExperience = 12,
                    SalaryRange = "30-40 Lacs PA",
                    MinSalaryLpa = 30,
                    MaxSalaryLpa = 40,
                    JobUrl = "https://www.naukri.com/job-listings-e2e-101",
                    Skills = new List<JobSkill>
                    {
                        new() { SkillName = "C#" },
                        new() { SkillName = ".NET" },
                        new() { SkillName = "Angular" },
                        new() { SkillName = "Microsoft Azure" },
                        new() { SkillName = "Microservices" }
                    }
                }
            });

        // 3. Mock Application Provider returning safe success confirmation
        var mockAppService = new Mock<IJobApplicationService>();
        mockAppService.Setup(a => a.ApplyAsync(It.IsAny<Job>(), It.IsAny<ResumeProfile>(), It.IsAny<ApplicationMode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApplicationSubmissionResult
            {
                Success = true,
                ConfirmationReference = "NAUKRI-CONF-E2E-101",
                StatusReason = "Application submitted successfully."
            });

        var workflow = new AutoApplyWorkflowService(
            mockSearchProvider.Object,
            matchingService,
            mockAppService.Object,
            duplicateService,
            jobRepo,
            appRepo,
            prefRepo,
            resumeRepo,
            settingsRepo,
            logRepo,
            NullLogger<AutoApplyWorkflowService>.Instance);

        // 4. Run Discovery & Matching
        var discoverySummary = await workflow.RunJobDiscoveryAndMatchingAsync();
        discoverySummary.JobsDiscovered.Should().Be(1);
        discoverySummary.JobsMatched.Should().Be(1);

        // 5. Verify Pending Application is recorded
        var pendingApps = await appRepo.GetApplicationsAsync(ApplicationStatus.PendingApproval);
        pendingApps.Should().HaveCount(1);
        var targetApp = pendingApps[0];
        targetApp.MatchingScore.Should().BeGreaterThanOrEqualTo(75.0);

        // 6. User approves and triggers Apply
        var applyResult = await workflow.ApplyToSingleJobAsync(targetApp.JobId, ApplicationMode.SemiAutomatic);
        applyResult.Success.Should().BeTrue();
        applyResult.ConfirmationReference.Should().Be("NAUKRI-CONF-E2E-101");

        // 7. Verify status transitioned to Applied
        var appliedApps = await appRepo.GetApplicationsAsync(ApplicationStatus.Applied);
        appliedApps.Should().HaveCount(1);
        appliedApps[0].AppliedAt.Should().NotBeNull();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}

