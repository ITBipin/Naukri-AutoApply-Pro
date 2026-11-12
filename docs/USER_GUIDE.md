# Naukri AutoApply Pro - User Guide

## 1. Quick Start
1. Launch `publish\NaukriAutoApplyPro\NaukriAutoApplyPro.Desktop.exe`.
2. On first launch, the local SQLite database is automatically generated at `%LOCALAPPDATA%\NaukriAutoApplyPro\Data\naukri.db` with the default candidate profile (9.5 Years, C# / .NET / Azure / Microservices / Angular).
3. Click **"Launch Browser"** to launch the browser and complete initial sign-in to Naukri. Your session is securely preserved in a dedicated persistent browser profile.

## 2. Navigating the Dashboard
- **Total Jobs Found**: Aggregate of all discovered jobs matching criteria.
- **Matching Jobs**: Jobs where the weighted matching score meets or exceeds the configured threshold (default 75%).
- **Applications Submitted**: Confirmed submitted applications with application reference numbers.
- **Pending Approval**: Jobs found and scored, queued for your manual review in Semi-Automatic mode.
- **Duplicate Jobs Skipped**: Prevents re-applying to identical jobs across runs.

## 3. Workflow Modes

### Semi-Automatic Mode (Default & Recommended)
1. Click **"Search Jobs Now"**.
2. Naukri AutoApply Pro gathers job postings and calculates matching scores against your active resume.
3. Review candidate jobs in the Dashboard table.
4. Select a job and click **"Approve Selected"** to trigger submission with live verification.

### Automatic Mode
1. Open **"Automation Settings"** in the sidebar.
2. Set Mode to **"Automatic"**.
3. Set your daily application limit (e.g., 25 applications/day) and run limit.
4. Click **"Start Automation"**. The engine will search, match, and apply automatically to qualifying jobs where no human interaction or external questionnaire is required.

## 4. Resume Management
1. Click **"Resume Management"** in the sidebar.
2. Click **"Upload Resume"** to import PDF, DOCX, or TXT resume files.
3. The parser extracts experience, skills, designation, and education.
4. Activate the profile you want the matching engine to evaluate against.

## 5. Scheduler Configuration
- Configure the daily scheduled run time (e.g. 10:00 AM).
- Naukri AutoApply Pro creates a native Windows Task Scheduler trigger (`schtasks.exe`) to reliably awaken and execute your job search.

## 6. Reports & Export
- Click **"Reports"** and **"Export to CSV"** to generate timestamped RFC 4180 compliant CSV reports of all job discovery and application history.

