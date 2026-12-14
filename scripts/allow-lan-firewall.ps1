# Opens Windows Firewall inbound TCP for MinMax API (5080) and Web (5081).
# Run elevated once on the home PC:
#   .\scripts\allow-lan-firewall.ps1

#Requires -RunAsAdministrator
$ErrorActionPreference = "Stop"

$rules = @(
    @{ Name = "MinMax API 5080"; Port = 5080 },
    @{ Name = "MinMax Web 5081"; Port = 5081 }
)

foreach ($rule in $rules) {
    $existing = Get-NetFirewallRule -DisplayName $rule.Name -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host "Already present: $($rule.Name)" -ForegroundColor DarkYellow
        continue
    }

    New-NetFirewallRule `
        -DisplayName $rule.Name `
        -Direction Inbound `
        -Action Allow `
        -Protocol TCP `
        -LocalPort $rule.Port `
        -Profile Private, Domain |
        Out-Null

    Write-Host "Added: $($rule.Name) (TCP $($rule.Port), Private+Domain)" -ForegroundColor Green
}

Write-Host ""
Write-Host "Next: .\scripts\show-home-urls.ps1  then open the Web URL on your phone."
