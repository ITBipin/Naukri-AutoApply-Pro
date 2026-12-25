# Setup Script for Naukri AutoApply Pro
$ErrorActionPreference = "Stop"

Write-Host "Setting up Naukri AutoApply Pro..." -ForegroundColor Cyan

# Check .NET SDK
$dotnetVersion = dotnet --version
Write-Host "Found .NET SDK: $dotnetVersion" -ForegroundColor Green

# Restore NuGet Packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore NaukriAutoApplyPro.sln

# Install Playwright browser dependencies
Write-Host "Installing Playwright browsers..." -ForegroundColor Yellow
dotnet tool install --global Microsoft.Playwright.CLI 2>$null
playwright install chromium 2>$null

Write-Host "Setup completed successfully!" -ForegroundColor Green

