# Test Execution Script
$ErrorActionPreference = "Stop"

Write-Host "Running Naukri AutoApply Pro Test Suite..." -ForegroundColor Cyan
dotnet test --logger "console;verbosity=normal"

Write-Host "All tests completed!" -ForegroundColor Green

