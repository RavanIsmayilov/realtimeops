<#
.SYNOPSIS
Installs a release, and goes back to the previous one when the new one is not healthy.
.EXAMPLE
.\Deploy-Release.ps1 -Version 1.4.0 -Package .\realtimeops-1.4.0.zip
.EXAMPLE
.\Deploy-Release.ps1 -Version 1.3.0
Goes back to a release that is still on the server. Database migrations are not undone.
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^[\w.-]+$')] [string] $Version,
    [string] $Package,
    [string] $Root = 'C:\RealtimeOps',
    [int] $TimeoutSeconds = 90,
    [int] $KeepReleases = 5
)

$ErrorActionPreference = 'Stop'
Import-Module WebAdministration
. (Join-Path $PSScriptRoot 'Common.ps1')

$release = Join-Path $Root "releases\$Version"

function Switch-Release([hashtable] $Paths) {
    foreach ($app in $Apps) {
        # A stopped pool releases its files and starts with the new path at once.
        if ((Get-WebAppPoolState $app.Pool).Value -ne 'Stopped') { Stop-WebAppPool $app.Pool }
        while ((Get-WebAppPoolState $app.Pool).Value -ne 'Stopped') { Start-Sleep -Milliseconds 200 }
        Set-ItemProperty "IIS:\Sites\$($app.Pool)" physicalPath $Paths[$app.Pool]
        Start-WebAppPool $app.Pool
    }
}

function Wait-Healthy {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    foreach ($app in $Apps) {
        while (-not (Test-Health $app)) {
            if ((Get-Date) -gt $deadline) { return $false }
            Start-Sleep -Seconds 2
        }
        Write-Host "$($app.Pool) is healthy"
    }
    $true
}

if ($Package) {
    if (Test-Path $release) { throw "$release exists. To start it again, leave out -Package." }
    Expand-Archive $Package $release
}
elseif (-not (Test-Path $release)) { throw "$release does not exist" }

if ($Package) {
    # Before the switch, so migrations must also work with the version that still runs.
    $env:ConnectionStrings__Postgres = Get-PoolSetting $ApiPool 'ConnectionStrings__Postgres'
    & "$release\migrate.exe"
    $migrationFailed = $LASTEXITCODE
    Remove-Item Env:\ConnectionStrings__Postgres
    if ($migrationFailed) { throw 'The migration failed. The old release still runs.' }
}

$old = @{}
$new = @{}
foreach ($app in $Apps) {
    $old[$app.Pool] = (Get-Item "IIS:\Sites\$($app.Pool)").physicalPath
    $new[$app.Pool] = Join-Path $release $app.Folder
}

Switch-Release $new
if (-not (Wait-Healthy)) {
    Switch-Release $old
    $restored = if ($old[$ApiPool] -like '*\empty') { 'There is no older release.' }
    elseif (Wait-Healthy) { "The old release runs again: $($old[$ApiPool])" }
    else { 'The old release is not healthy either.' }
    throw "$Version was not healthy after $TimeoutSeconds seconds. $restored Run Get-ServerReport.ps1 for the cause."
}

$inUse = @($old[$ApiPool], $new[$ApiPool]) | Split-Path -Parent
Get-ChildItem (Join-Path $Root 'releases') -Directory | Sort-Object CreationTime -Descending |
    Select-Object -Skip $KeepReleases | Where-Object { $_.FullName -notin $inUse } | Remove-Item -Recurse -Force

Write-Host "$Version is live"
