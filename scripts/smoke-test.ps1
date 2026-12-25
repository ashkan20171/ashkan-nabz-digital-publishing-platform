param(
  [string]$ApiBase = "https://localhost:7001",
  [string]$WebBase = "http://localhost:5173"
)
$ErrorActionPreference = 'Stop'
Write-Host "Checking Ashkan Nabz API readiness..."
$health = Invoke-RestMethod -Uri "$ApiBase/api/health/ready" -SkipCertificateCheck
if ($health.status -ne 'ready') { throw "API readiness check failed" }
Write-Host "Checking public polls endpoint..."
$null = Invoke-RestMethod -Uri "$ApiBase/api/polls" -SkipCertificateCheck
Write-Host "Checking frontend..."
$response = Invoke-WebRequest -Uri $WebBase
if ($response.StatusCode -ne 200) { throw "Frontend returned $($response.StatusCode)" }
Write-Host "Smoke tests passed." -ForegroundColor Green
