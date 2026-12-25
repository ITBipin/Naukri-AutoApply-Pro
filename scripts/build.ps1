# Build Script for Naukri AutoApply Pro
$ErrorActionPreference = "Stop"

Write-Host "Building Naukri AutoApply Pro Solution..." -ForegroundColor Cyan
dotnet build NaukriAutoApplyPro.sln -c Release

Write-Host "Publishing Desktop application..." -ForegroundColor Cyan
dotnet publish src/NaukriAutoApplyPro.Desktop/NaukriAutoApplyPro.Desktop.csproj -c Release -o publish/NaukriAutoApplyPro

Write-Host "Build and Publish succeeded! Executable at publish/NaukriAutoApplyPro/NaukriAutoApplyPro.Desktop.exe" -ForegroundColor Green

