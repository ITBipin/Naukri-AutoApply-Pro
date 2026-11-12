using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using NaukriAutoApplyPro.Domain.Enums;
using NaukriAutoApplyPro.Domain.Models;

namespace NaukriAutoApplyPro.BrowserAutomation;

public interface IBrowserAutomationService : IAsyncDisposable
{
    BrowserStatus CurrentStatus { get; }
    Task<bool> LaunchAsync(bool headless = false, string? userDataDir = null, CancellationToken ct = default);
    Task<BrowserStateInfo> CheckLoginStatusAsync(CancellationToken ct = default);
    Task<bool> NavigateToNaukriLoginAsync(CancellationToken ct = default);
    Task<string?> CaptureScreenshotAsync(string stepName, CancellationToken ct = default);
    Task CloseAsync(CancellationToken ct = default);
    Task<IPage?> GetCurrentPageAsync();
}

public class PlaywrightBrowserAutomationService : IBrowserAutomationService
{
    private readonly ILogger<PlaywrightBrowserAutomationService> _logger;
    private IPlaywright? _playwright;
    private IBrowserContext? _context;
    private IPage? _activePage;
    private BrowserStatus _status = BrowserStatus.Disconnected;

    public BrowserStatus CurrentStatus => _status;

    public PlaywrightBrowserAutomationService(ILogger<PlaywrightBrowserAutomationService> logger)
    {
        _logger = logger;
    }

    public async Task<IPage?> GetCurrentPageAsync() => _activePage;

    public async Task<bool> LaunchAsync(bool headless = false, string? userDataDir = null, CancellationToken ct = default)
    {
        try
        {
            _status = BrowserStatus.Connecting;
            _logger.LogInformation("Initializing Playwright and launching Chromium browser (Headless={Headless})...", headless);
            
            _playwright = await Playwright.CreateAsync();

            var defaultProfileDir = string.IsNullOrWhiteSpace(userDataDir)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NaukriAutoApplyPro", "BrowserProfile")
                : userDataDir;

            if (!Directory.Exists(defaultProfileDir))
            {
                Directory.CreateDirectory(defaultProfileDir);
            }

            // Auto-detect installed Google Chrome or Microsoft Edge
            string? browserExecutable = null;
            var chromeCandidate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe");
            var chromeCandidateX86 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe");
            var edgeCandidate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe");

            if (File.Exists(chromeCandidate)) browserExecutable = chromeCandidate;
            else if (File.Exists(chromeCandidateX86)) browserExecutable = chromeCandidateX86;
            else if (File.Exists(edgeCandidate)) browserExecutable = edgeCandidate;

            _logger.LogInformation("Using browser binary: {Executable}", browserExecutable ?? "Default Playwright Chromium");

            var launchOptions = new BrowserTypeLaunchPersistentContextOptions
            {
                Headless = headless,
                Args = new[] { "--disable-blink-features=AutomationControlled", "--start-maximized" },
                ViewportSize = ViewportSize.NoViewport
            };

            if (!string.IsNullOrEmpty(browserExecutable))
            {
                launchOptions.ExecutablePath = browserExecutable;
            }

            // Launch persistent context so user logins, cookies, and sessions are safely preserved
            _context = await _playwright.Chromium.LaunchPersistentContextAsync(defaultProfileDir, launchOptions);

            _activePage = _context.Pages.Count > 0 ? _context.Pages[0] : await _context.NewPageAsync();
            _status = BrowserStatus.Connected;
            _logger.LogInformation("Chromium browser successfully initialized with persistent profile at: {Path}", defaultProfileDir);
            return true;
        }
        catch (Exception ex)
        {
            _status = BrowserStatus.Error;
            _logger.LogError(ex, "Failed to launch Playwright browser. Please ensure Playwright browsers are installed.");
            return false;
        }
    }

    public async Task<BrowserStateInfo> CheckLoginStatusAsync(CancellationToken ct = default)
    {
        if (_activePage == null)
        {
            return new BrowserStateInfo
            {
                IsRunning = false,
                IsLoggedIn = false,
                StatusMessage = "Browser is not running"
            };
        }

        try
        {
            var url = _activePage.Url;
            // Naukri logged in indicator check
            // E.g., Naukri navigation bar with user profile element or my-naukri dashboard
            bool isLoggedIn = false;
            if (url.Contains("naukri.com", StringComparison.OrdinalIgnoreCase))
            {
                // Permitted non-intrusive check: look for profile icon or logged-in greeting
                var profileElement = await _activePage.QuerySelectorAsync(".nI-gNb-drawer, .view-profile-wrapper, a[href*='mynaukri']");
                isLoggedIn = (profileElement != null);
            }

            _status = isLoggedIn ? BrowserStatus.Connected : BrowserStatus.RequiresLogin;

            return new BrowserStateInfo
            {
                IsRunning = true,
                IsLoggedIn = isLoggedIn,
                CurrentUrl = url,
                StatusMessage = isLoggedIn ? "Logged into Naukri.com" : "Not logged in or on login page"
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while checking Naukri login status");
            return new BrowserStateInfo
            {
                IsRunning = true,
                IsLoggedIn = false,
                CurrentUrl = _activePage?.Url ?? string.Empty,
                StatusMessage = $"Error checking status: {ex.Message}"
            };
        }
    }

    public async Task<bool> NavigateToNaukriLoginAsync(CancellationToken ct = default)
    {
        if (_activePage == null) return false;

        try
        {
            _logger.LogInformation("Navigating to Naukri login page for manual/secure sign-in...");
            await _activePage.GotoAsync("https://www.naukri.com/nlogin/login", new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 30000
            });
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to navigate to Naukri login page.");
            return false;
        }
    }

    public async Task<string?> CaptureScreenshotAsync(string stepName, CancellationToken ct = default)
    {
        if (_activePage == null) return null;

        try
        {
            var screenshotsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NaukriAutoApplyPro", "Screenshots");

            if (!Directory.Exists(screenshotsDir))
            {
                Directory.CreateDirectory(screenshotsDir);
            }

            var fileName = $"Screenshot_{stepName}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            var fullPath = Path.Combine(screenshotsDir, fileName);

            await _activePage.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = fullPath,
                FullPage = false
            });

            _logger.LogInformation("Diagnostic screenshot captured at: {Path}", fullPath);
            return fullPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to capture screenshot for step: {StepName}", stepName);
            return null;
        }
    }

    public async Task CloseAsync(CancellationToken ct = default)
    {
        try
        {
            if (_context != null)
            {
                await _context.CloseAsync();
                _context = null;
            }
            if (_playwright != null)
            {
                _playwright.Dispose();
                _playwright = null;
            }
            _activePage = null;
            _status = BrowserStatus.Disconnected;
            _logger.LogInformation("Browser session closed cleanly.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while closing browser session");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        GC.SuppressFinalize(this);
    }
}

