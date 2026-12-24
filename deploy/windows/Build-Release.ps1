<#
.SYNOPSIS
Builds one zip file with the API, the website and the database migrations.
.EXAMPLE
./deploy/windows/Build-Release.ps1 -Version 1.4.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^[\w.-]+$')] [string] $Version,
    [string] $Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Join-Path $PSScriptRoot '../..')

$output = "artifacts/$Version"
if (Test-Path $output) { throw "$output exists. Choose a new version." }

foreach ($app in 'Api', 'Web') {
    dotnet publish "src/RealtimeOps.$app" --configuration Release --output "$output/$($app.ToLower())"
}
dotnet tool restore
dotnet ef migrations bundle --project src/RealtimeOps.Infrastructure --startup-project src/RealtimeOps.Api `
    --configuration Release --self-contained --target-runtime $Runtime --output "$output/migrate.exe"

Compress-Archive -Path "$output/*" -DestinationPath "artifacts/realtimeops-$Version.zip"
Write-Output "Built artifacts/realtimeops-$Version.zip"
