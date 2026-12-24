<#
.SYNOPSIS
Shows the state of the sites and why one does not work. It changes nothing. The exit code is 1 when it finds a problem.
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string] $Root = 'C:\RealtimeOps',
    [int] $Hours = 1
)

$ErrorActionPreference = 'Stop'
Import-Module WebAdministration
. (Join-Path $PSScriptRoot 'Common.ps1')
$problems = @()

foreach ($app in $Apps) {
    $site = Get-Item "IIS:\Sites\$($app.Pool)"
    $hostName = Get-HostName $app.Pool
    $poolState = (Get-WebAppPoolState $app.Pool).Value
    $healthy = Test-Health $app
    $certificate = Get-Item "Cert:\LocalMachine\My\$((Get-WebBinding $app.Pool -Protocol https).certificateHash)"
    $daysLeft = [int] ($certificate.NotAfter - (Get-Date)).TotalDays

    [pscustomobject]@{
        Site = $app.Pool; Host = $hostName; SiteState = $site.State; PoolState = $poolState
        Healthy = $healthy; CertificateDays = $daysLeft; Path = $site.physicalPath
    } | Format-List

    if ($site.State -ne 'Started') { $problems += "$($app.Pool): the site is stopped. Start-Website $($app.Pool)" }
    # IIS stops a pool after five crashes in five minutes.
    if ($poolState -ne 'Started') { $problems += "$($app.Pool): the pool is stopped. Fix the error below, then Start-WebAppPool $($app.Pool)" }
    elseif (-not $healthy) { $problems += "$($app.Pool): https://$hostName$($app.HealthPath) fails" }
    if ($daysLeft -lt 21) { $problems += "$($app.Pool): the certificate ends in $daysLeft days" }
}

$drive = Get-PSDrive (Split-Path $Root -Qualifier).TrimEnd(':')
if ($drive.Free -lt 2GB) { $problems += "only $([math]::Round($drive.Free / 1GB, 1)) GB free on $($drive.Name):" }

$filter = @{
    LogName = 'Application'; Level = 1, 2; StartTime = (Get-Date).AddHours(-$Hours)
    ProviderName = 'IIS AspNetCore Module V2', '.NET Runtime'
}
$events = Get-WinEvent -FilterHashtable $filter -MaxEvents 5 -ErrorAction SilentlyContinue
if ($events) {
    'Event log:'
    $events | ForEach-Object { "  $($_.TimeCreated.ToString('u')) $(($_.Message -split '\r?\n' | Select-Object -First 12) -join "`n    ")" }
}

$logs = Get-ChildItem (Join-Path $Root 'logs') -Filter *.log | Where-Object LastWriteTime -gt (Get-Date).AddHours(-$Hours)
$errors = $logs | Select-String -Pattern '\[(ERR|FTL)\]' | Select-Object -Last 10
if ($errors) {
    'Application log:'
    $errors | ForEach-Object { "  $($_.Filename): $($_.Line)" }
}

if ($problems) {
    'Problems:'
    $problems | ForEach-Object { "  $_" }
    exit 1
}
'No problems found'
