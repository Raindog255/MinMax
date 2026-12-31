# Prints LAN and Tailscale URLs for MinMax API (:5080) and Web (:5081).
# Usage: .\scripts\show-home-urls.ps1

$ErrorActionPreference = "Stop"

function Get-LanIPv4 {
    Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
        Where-Object {
            $_.IPAddress -notlike '127.*' -and
            $_.PrefixOrigin -ne 'WellKnown' -and
            $_.IPAddress -notlike '169.254.*'
        } |
        Sort-Object -Property InterfaceMetric, PrefixLength |
        Select-Object -ExpandProperty IPAddress -Unique
}

function Get-TailscaleIPv4 {
    $ts = Get-Command tailscale -ErrorAction SilentlyContinue
    if (-not $ts) { return @() }
    try {
        $json = & tailscale status --json 2>$null | ConvertFrom-Json
        $self = $json.Self
        if ($self.TailscaleIPs) {
            return @($self.TailscaleIPs | Where-Object { $_ -match '^\d+\.\d+\.\d+\.\d+$' })
        }
    } catch { }
    return @()
}

Write-Host "MinMax home access URLs (no paid hosting required)" -ForegroundColor Cyan
Write-Host ""
Write-Host "Local (this PC):"
Write-Host "  API  http://127.0.0.1:5080"
Write-Host "  Web  http://127.0.0.1:5081"
Write-Host ""

$lan = @(Get-LanIPv4)
if ($lan.Count -eq 0) {
    Write-Host "LAN: no non-loopback IPv4 found." -ForegroundColor Yellow
} else {
    Write-Host "LAN (same Wi-Fi as phone):"
    foreach ($ip in $lan) {
        Write-Host "  API  http://${ip}:5080"
        Write-Host "  Web  http://${ip}:5081"
    }
    Write-Host ""
}

$tail = @(Get-TailscaleIPv4)
if ($tail.Count -eq 0) {
    Write-Host "Tailscale: not detected (install Tailscale and run 'tailscale up' for remote phone access)." -ForegroundColor DarkYellow
} else {
    Write-Host "Tailscale:"
    foreach ($ip in $tail) {
        Write-Host "  API  http://${ip}:5080"
        Write-Host "  Web  http://${ip}:5081"
    }
    Write-Host ""
    Write-Host "Tip: open the Web URL on your phone; Api:BaseUrl localhost is rewritten to this host automatically."
    Write-Host ""
    Write-Host "Set up HTTPS with 'tailscale serve'? Then use only the HTTPS URL that 'tailscale serve status' shows" -ForegroundColor Yellow
    Write-Host "(port 8443). The http:// Tailscale URLs above should load the page but not its data." -ForegroundColor Yellow
    Write-Host "Steps: README, 'HTTPS through Tailscale'."
}

Write-Host ""
Write-Host "If the phone cannot connect over LAN, run (admin): .\scripts\allow-lan-firewall.ps1"
Write-Host "Its rules skip networks Windows has set to Public. The Tailscale HTTPS route doesn't need it."
