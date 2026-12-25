using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NaukriAutoApplyPro.Application.Contracts;
using NaukriAutoApplyPro.Application.Services;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using Xunit;

namespace NaukriAutoApplyPro.UnitTests;

public class DuplicateDetectionTests
{
    [Fact]
    public async Task IsDuplicateJob_ShouldReturnTrue_WhenUrlMatchesExisting()
    {
        var jobRepoMock = new Mock<IJobRepository>();
        var appRepoMock = new Mock<IJobApplicationRepository>();

        jobRepoMock.Setup(r => r.ExistsAsync("JOB123", "https://naukri.com/job-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new DuplicateDetectionService(jobRepoMock.Object, appRepoMock.Object, NullLogger<DuplicateDetectionService>.Instance);

        var job = new Job
        {
            ExternalJobId = "JOB123",
            JobUrl = "https://naukri.com/job-123",
            CompanyName = "Acme Corp",
            JobTitle = "Senior Lead"
        };

        var isDup = await service.IsDuplicateJobAsync(job);
        isDup.Should().BeTrue();
    }

    [Fact]
    public async Task IsDuplicateJob_ShouldReturnTrue_WhenCompanyAndTitleMatchExistingApplication()
    {
        var jobRepoMock = new Mock<IJobRepository>();
        var appRepoMock = new Mock<IJobApplicationRepository>();

        jobRepoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var existingApplications = new List<JobApplication>
        {
            new()
            {
                Job = new Job { CompanyName = "Microsoft", JobTitle = "Principal Software Engineer" },
                Status = ApplicationStatus.Applied
            }
        };

        appRepoMock.Setup(r => r.GetApplicationsAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingApplications);

        var service = new DuplicateDetectionService(jobRepoMock.Object, appRepoMock.Object, NullLogger<DuplicateDetectionService>.Instance);

        var newJob = new Job
        {
            ExternalJobId = "NEW456",
            JobUrl = "https://naukri.com/job-new456",
            CompanyName = "Microsoft",
            JobTitle = "Principal Software Engineer"
        };

        var isDup = await service.IsDuplicateJobAsync(newJob);
        isDup.Should().BeTrue();
    }
}

