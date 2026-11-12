using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.BrowserAutomation;

public interface IJobApplicationService
{
    Task<ApplicationSubmissionResult> ApplyAsync(Job job, ResumeProfile resume, ApplicationMode mode, CancellationToken ct = default);
}

public class PlaywrightJobApplicationService : IJobApplicationService
{
    private readonly IBrowserAutomationService _browserService;
    private readonly ILogger<PlaywrightJobApplicationService> _logger;

    public PlaywrightJobApplicationService(
        IBrowserAutomationService browserService,
        ILogger<PlaywrightJobApplicationService> logger)
    {
        _browserService = browserService;
        _logger = logger;
    }

    public async Task<ApplicationSubmissionResult> ApplyAsync(Job job, ResumeProfile resume, ApplicationMode mode, CancellationToken ct = default)
    {
        _logger.LogInformation("Processing application for Job [{JobTitle} at {Company}] in Mode: {Mode}", job.JobTitle, job.CompanyName, mode);

        var page = await _browserService.GetCurrentPageAsync();
        if (page == null)
        {
            var launched = await _browserService.LaunchAsync(headless: false, ct: ct);
            if (!launched)
            {
                return new ApplicationSubmissionResult
                {
                    Success = false,
                    StatusReason = "Could not launch browser session"
                };
            }
            page = await _browserService.GetCurrentPageAsync();
        }

        if (page == null)
        {
            return new ApplicationSubmissionResult
            {
                Success = false,
                StatusReason = "Browser page not available"
            };
        }

        try
        {
            await page.GotoAsync(job.JobUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });

            // Check if already applied on Naukri UI
            var alreadyApplied = await page.QuerySelectorAsync(".already-applied, :text-matches('Already Applied', 'i')");
            if (alreadyApplied != null)
            {
                return new ApplicationSubmissionResult
                {
                    Success = true,
                    StatusReason = "Already applied on Naukri",
                    ConfirmationReference = "Naukri-Already-Applied"
                };
            }

            // Look for standard Apply button: "Apply", "Apply on Company Site", or "Apply on Naukri"
            var applyBtn = await page.QuerySelectorAsync("#apply-button, .apply-button, button:has-text('Apply'), a:has-text('Apply')");
            if (applyBtn == null)
            {
                var ssPath = await _browserService.CaptureScreenshotAsync("Apply_Button_Not_Found", ct);
                return new ApplicationSubmissionResult
                {
                    Success = false,
                    RequiresManualAction = true,
                    StatusReason = "Apply button not found on job page (may require external application or login)",
                    ScreenshotPath = ssPath
                };
            }

            var btnText = (await applyBtn.InnerTextAsync()).Trim();

            // Compliance safeguard: If it says "Apply on Company Site", do NOT auto-fill external unknown systems
            if (btnText.Contains("Company Site", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Job requires applying on external company website. Halting automated submission per compliance rules.");
                return new ApplicationSubmissionResult
                {
                    Success = false,
                    RequiresManualAction = true,
                    StatusReason = "Redirects to external company portal. Manual application required per safety rules."
                };
            }

            // Click Apply
            await applyBtn.ClickAsync();
            await page.WaitForTimeoutAsync(2000);

            // Check if questionnaires, chatbot, or forms appeared
            var chatbotOrForm = await page.QuerySelectorAsync(".bot-container, .apply-message, .form-container, .chatbot, .apply-modal");
            if (chatbotOrForm != null)
            {
                // In Semi-Automatic or Automatic mode, never fabricate questions/salary/notice period
                var ssPath = await _browserService.CaptureScreenshotAsync("Employer_Questionnaire_Detected", ct);
                _logger.LogInformation("Employer questionnaire or custom application form detected. Flagging for manual completion.");
                return new ApplicationSubmissionResult
                {
                    Success = false,
                    RequiresManualAction = true,
                    StatusReason = "Employer questionnaire or custom form requires manual candidate responses.",
                    ScreenshotPath = ssPath
                };
            }

            // Check for success confirmation
            var successBanner = await page.QuerySelectorAsync(".apply-success, :text-matches('Application sent', 'i'), :text-matches('Applied successfully', 'i'), :text-matches('successfully applied', 'i')");
            if (successBanner != null)
            {
                var refCode = $"NAUKRI-{DateTime.UtcNow:yyyyMMdd}-{job.ExternalJobId}";
                _logger.LogInformation("Application confirmed successful with reference: {Ref}", refCode);
                return new ApplicationSubmissionResult
                {
                    Success = true,
                    ConfirmationReference = refCode,
                    StatusReason = "Application successfully submitted and confirmed."
                };
            }

            // Fallback: If no explicit confirmation signal was detected
            var fallbackSs = await _browserService.CaptureScreenshotAsync("Submission_Unconfirmed", ct);
            return new ApplicationSubmissionResult
            {
                Success = false,
                RequiresManualAction = true,
                StatusReason = "Application clicked but positive confirmation signal was not received. Checked for manual verification.",
                ScreenshotPath = fallbackSs
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during job application submission for {Url}", job.JobUrl);
            var errSs = await _browserService.CaptureScreenshotAsync("Apply_Exception", ct);
            return new ApplicationSubmissionResult
            {
                Success = false,
                StatusReason = $"Application error: {ex.Message}",
                ScreenshotPath = errSs
            };
        }
    }
}

