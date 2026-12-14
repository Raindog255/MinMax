# Starts MinMax API + Web bound for LAN/Tailscale phone access (0.0.0.0).
# Usage (two windows if you prefer logs separate — this script starts both jobs):
#   .\scripts\run-home.ps1
#
# Prerequisites: SpotHub Postgres up; then open the Web URL from show-home-urls.ps1 on your phone.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Starting MinMax for home / phone access (binds 0.0.0.0 via launchSettings)..." -ForegroundColor Cyan
& "$PSScriptRoot\show-home-urls.ps1"

$api = Start-Process -FilePath "dotnet" -ArgumentList @("run", "--project", "src/MinMax.Service", "--launch-profile", "http") -PassThru -NoNewWindow
Start-Sleep -Seconds 2
$web = Start-Process -FilePath "dotnet" -ArgumentList @("run", "--project", "src/MinMax.Web", "--launch-profile", "http") -PassThru -NoNewWindow

Write-Host ""
Write-Host "API PID $($api.Id)  Web PID $($web.Id)"
Write-Host "Press Ctrl+C to stop this helper (also stops child processes if still attached)."
try {
    Wait-Process -Id @($api.Id, $web.Id)
} finally {
    foreach ($p in @($api, $web)) {
        if ($p -and -not $p.HasExited) {
            Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
        }
    }
}
