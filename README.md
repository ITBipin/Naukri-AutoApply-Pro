# Naukri AutoApply Pro

**Naukri AutoApply Pro** is a modern, enterprise-grade Windows desktop application built with C#, .NET 10, WPF, Microsoft Playwright, Entity Framework Core, SQLite, and Serilog. It automates job discovery, analyzes candidate resume profiles against live job descriptions, calculates intelligent weighted matching percentages, prevents duplicates, and facilitates safe Semi-Automatic and Automatic job applications on Naukri.com.

---

## 🌟 Key Capabilities

1. **Intelligent Job Matching Engine**:
   - Calculates weighted match scores across 6 dimensions:
     - Technical Skills (40%)
     - Experience Range (20%)
     - Job Designation (15%)
     - Preferred Locations (10%)
     - Salary Expectations (10%)
     - Other Preferences & Exclusions (5%)
   - Exact and related skill matching taxonomy (e.g. C# ↔ .NET, Angular ↔ TypeScript, Azure ↔ Cloud).
   - Mandatory skill enforcement and explainable scoring.

2. **Resume Management**:
   - Extract text and technical skills automatically from PDF, DOCX, and TXT files.
   - Automatically detects total experience, designations, education, and certifications.
   - Supports multiple resume profiles with an active profile selector.

3. **Semi-Automatic & Automatic Modes**:
   - **Semi-Automatic Mode**: System searches and scores jobs, queueing eligible jobs for candidate one-click review and approval before submitting.
   - **Automatic Mode**: Automatically discovers, filters, checks duplicate constraints, validates mandatory requirements, and submits applications up to daily configured limits.

4. **Strict Safety & Compliance**:
   - Never bypasses CAPTCHA, bot detection, or OTPs. Pauses safely for user verification.
   - Detects custom employer questionnaires and redirects to company portals, flagging them for human manual completion with diagnostic screenshots.
   - Never fabricates candidate details or legal declarations.

5. **Modern WPF Desktop Dashboard**:
   - Modern dark theme with responsive sidebar navigation.
   - Real-time statistics: Total Jobs Found, Matching Jobs, Applications Submitted, Pending Approval, Duplicates Skipped, Average Match Score.
   - Real-time Chrome connection status indicator.

6. **Windows Task Scheduler & Background Worker**:
   - Integrated with Windows Task Scheduler (`schtasks.exe`) for daily automatic triggers.
   - In-app background worker with concurrency locking to prevent multiple overlapping runs.

7. **Security & Diagnostics**:
   - Windows DPAPI encryption for secure credential storage.
   - Automated diagnostic screenshot capture on application checkpoints or errors.
   - CSV reporting export with RFC 4180 standard formatting.

---

## 🏗️ Architecture

```
NaukriAutoApplyPro.sln
├── src/
│   ├── NaukriAutoApplyPro.Domain/               # Core entities, enums, domain models
│   ├── NaukriAutoApplyPro.Application/          # Repository contracts, workflow & duplicate services
│   ├── NaukriAutoApplyPro.Data/                 # SQLite DbContext, EF Core configurations, repositories
│   ├── NaukriAutoApplyPro.JobMatching/          # Weighted scoring matching engine
│   ├── NaukriAutoApplyPro.BrowserAutomation/    # Microsoft Playwright Chromium automation & search providers
│   ├── NaukriAutoApplyPro.Infrastructure/       # Resume parser (PdfPig/OpenXml), DPAPI storage, CSV reporting
│   ├── NaukriAutoApplyPro.Scheduler/            # Windows Task Scheduler & Background Worker
│   └── NaukriAutoApplyPro.Desktop/              # WPF Desktop App, MVVM ViewModels, Styles & Main Dashboard
│
└── tests/
    ├── NaukriAutoApplyPro.UnitTests/            # Resume parser, job matching, duplicate detection tests
    ├── NaukriAutoApplyPro.IntegrationTests/     # SQLite in-memory and repository integration tests
    └── NaukriAutoApplyPro.EndToEndTests/        # Complete end-to-end workflow verification tests
```

---

## 🚀 Prerequisites

- Windows 10 / 11 (x64)
- .NET 10 Runtime or SDK
- Google Chrome or Microsoft Edge installed

---

## 🛠️ Build and Test Commands

### 1. Build the Solution
```powershell
dotnet build NaukriAutoApplyPro.sln
```

### 2. Run All Tests
```powershell
dotnet test
```

### 3. Publish Executable
```powershell
dotnet publish src/NaukriAutoApplyPro.Desktop/NaukriAutoApplyPro.Desktop.csproj -c Release -o publish/NaukriAutoApplyPro
```

---

## 🏃 Running the Application

To run the published desktop application:
```powershell
.\publish\NaukriAutoApplyPro\NaukriAutoApplyPro.Desktop.exe
```

Or run from source:
```powershell
dotnet run --project src/NaukriAutoApplyPro.Desktop/NaukriAutoApplyPro.Desktop.csproj
```

---

## 📁 Application Data & Database Location

All persistent application data is stored in the user profile:
- **Database**: `%LOCALAPPDATA%\NaukriAutoApplyPro\Data\naukri.db`
- **Logs**: `%LOCALAPPDATA%\NaukriAutoApplyPro\Logs\naukri-autoapply-*.log`
- **Screenshots**: `%LOCALAPPDATA%\NaukriAutoApplyPro\Screenshots\`
- **Secure Credentials**: `%LOCALAPPDATA%\NaukriAutoApplyPro\Secure\`
- **Browser Profile**: `%LOCALAPPDATA%\NaukriAutoApplyPro\BrowserProfile\`

