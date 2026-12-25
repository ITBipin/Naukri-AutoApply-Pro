using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.BrowserAutomation;

public interface IJobSearchProvider
{
    string ProviderName { get; }
    Task<IReadOnlyList<Job>> SearchJobsAsync(JobFilterCriteria criteria, CancellationToken ct = default);
}

public class NaukriJobSearchProvider : IJobSearchProvider
{
    private readonly IBrowserAutomationService _browserService;
    private readonly ILogger<NaukriJobSearchProvider> _logger;

    public string ProviderName => "Naukri";

    public NaukriJobSearchProvider(
        IBrowserAutomationService browserService,
        ILogger<NaukriJobSearchProvider> logger)
    {
        _browserService = browserService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Job>> SearchJobsAsync(JobFilterCriteria criteria, CancellationToken ct = default)
    {
        _logger.LogInformation("Searching Naukri jobs: Keywords='{Keywords}', Location='{Location}'", criteria.Keywords, criteria.Location);
        
        var page = await _browserService.GetCurrentPageAsync();
        if (page == null)
        {
            _logger.LogWarning("Browser page not ready. Launching browser...");
            var launched = await _browserService.LaunchAsync(headless: false, ct: ct);
            if (!launched)
            {
                _logger.LogError("Unable to launch browser for search.");
                return Array.Empty<Job>();
            }
            page = await _browserService.GetCurrentPageAsync();
        }

        if (page == null) return Array.Empty<Job>();

        try
        {
            // Build search URL conforming to standard Naukri search query format
            var kwEncoded = Uri.EscapeDataString(criteria.Keywords.Replace(" ", "-").ToLowerInvariant());
            var locEncoded = string.IsNullOrWhiteSpace(criteria.Location) ? "" : Uri.EscapeDataString(criteria.Location.Replace(" ", "-").ToLowerInvariant());
            
            var searchUrl = string.IsNullOrWhiteSpace(locEncoded)
                ? $"https://www.naukri.com/{kwEncoded}-jobs"
                : $"https://www.naukri.com/{kwEncoded}-jobs-in-{locEncoded}";

            _logger.LogInformation("Navigating to search URL: {SearchUrl}", searchUrl);
            await page.GotoAsync(searchUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });

            // Check if blocked / captcha
            var title = await page.TitleAsync();
            if (title.Contains("Access Denied", StringComparison.OrdinalIgnoreCase) ||
                title.Contains("Cloudflare", StringComparison.OrdinalIgnoreCase) ||
                await page.QuerySelectorAsync("#challenge-running, .captcha-container") != null)
            {
                _logger.LogWarning("Naukri access challenge or CAPTCHA detected. Human interaction required.");
                await _browserService.CaptureScreenshotAsync("Search_Captcha_Encountered", ct);
                return Array.Empty<Job>();
            }

            // Wait for dynamic job card container to load
            try
            {
                await page.WaitForSelectorAsync(".srp-jobtuple-wrapper, article.jobTuple, .cust-job-tuple, [data-job-id]", new PageWaitForSelectorOptions { Timeout = 12000 });
            }
            catch
            {
                // Proceed to extract whatever is rendered
            }

            // Extract job cards permitted from the standard page view
            var jobElements = await page.QuerySelectorAllAsync(".srp-jobtuple-wrapper, article.jobTuple, .cust-job-tuple, .row[data-job-id]");
            var results = new List<Job>();

            foreach (var card in jobElements)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var titleEl = await card.QuerySelectorAsync("a.title, .title, [class*='title']");
                    var compEl = await card.QuerySelectorAsync("a.comp-name, .comp-name, .subTitle, [class*='comp-name']");
                    var expEl = await card.QuerySelectorAsync(".expwdth, .experience, [class*='exp']");
                    var salEl = await card.QuerySelectorAsync(".salwdth, .salary, [class*='sal']");
                    var locEl = await card.QuerySelectorAsync(".locwdth, .location, [class*='loc']");
                    var tags = await card.QuerySelectorAllAsync(".tag-li, .dot-gt-li, .tags-gt li, [class*='tag']");

                    var jobTitle = titleEl != null ? (await titleEl.InnerTextAsync()).Trim() : "";
                    var company = compEl != null ? (await compEl.InnerTextAsync()).Trim() : "";
                    var expText = expEl != null ? (await expEl.InnerTextAsync()).Trim() : "";
                    var salText = salEl != null ? (await salEl.InnerTextAsync()).Trim() : "";
                    var locText = locEl != null ? (await locEl.InnerTextAsync()).Trim() : "";
                    var jobUrl = titleEl != null ? (await titleEl.GetAttributeAsync("href")) ?? "" : "";

                    var skillsList = new List<string>();
                    foreach (var tag in tags)
                    {
                        var tagText = (await tag.InnerTextAsync()).Trim();
                        if (!string.IsNullOrEmpty(tagText)) skillsList.Add(tagText);
                    }

                    if (!string.IsNullOrEmpty(jobTitle) && !string.IsNullOrEmpty(jobUrl))
                    {
                        var externalId = ExtractJobIdFromUrl(jobUrl);

                        var job = new Job
                        {
                            ExternalJobId = externalId,
                            JobTitle = jobTitle,
                            CompanyName = company,
                            Location = locText,
                            ExperienceRange = expText,
                            SalaryRange = salText,
                            RequiredSkillsRaw = string.Join(", ", skillsList),
                            JobUrl = jobUrl,
                            PostedDate = DateTime.UtcNow,
                            JobSource = "Naukri",
                            DiscoveredDate = DateTime.UtcNow,
                            ApplicationStatus = ApplicationStatus.Discovered
                        };

                        foreach (var sk in skillsList)
                        {
                            job.Skills.Add(new JobSkill { SkillName = sk });
                        }

                        results.Add(job);
                    }
                }
                catch (Exception cardEx)
                {
                    _logger.LogDebug(cardEx, "Error parsing individual job card element");
                }
            }

            _logger.LogInformation("Discovered {Count} jobs on Naukri search page.", results.Count);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute Naukri job search");
            await _browserService.CaptureScreenshotAsync("Search_Error", ct);
            return Array.Empty<Job>();
        }
    }

    private static string ExtractJobIdFromUrl(string url)
    {
        var match = System.Text.RegularExpressions.Regex.Match(url, @"-([0-9]{5,})");
        if (match.Success) return match.Groups[1].Value;
        return Guid.NewGuid().ToString("N")[..12];
    }
}

