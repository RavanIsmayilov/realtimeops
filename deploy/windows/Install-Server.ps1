<#
.SYNOPSIS
Prepares a Windows server once: IIS, the .NET hosting bundle, two sites with HTTPS, and their settings.
.DESCRIPTION
Run it as administrator in Windows PowerShell. You can run it again to change a setting. It keeps the JWT key.
The certificate must be in LocalMachine\My and cover both host names.
.EXAMPLE
.\Install-Server.ps1 -WebHost ops.example.com -ApiHost api.ops.example.com -CertificateThumbprint ABC123... `
    -ConnectionString (Read-Host 'Connection string' -AsSecureString)
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $WebHost,
    [Parameter(Mandatory)] [string] $ApiHost,
    [Parameter(Mandatory)] [string] $CertificateThumbprint,
    [Parameter(Mandatory)] [securestring] $ConnectionString,
    [string] $Root = 'C:\RealtimeOps'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Common.ps1')

if (-not (Test-Path "Cert:\LocalMachine\My\$CertificateThumbprint")) {
    throw "Certificate $CertificateThumbprint is not in LocalMachine\My"
}

Write-Host 'Installing IIS'
# SignalR and Blazor need WebSockets.
Install-WindowsFeature Web-Server, Web-WebSockets, Web-Mgmt-Console | Out-Null

if (-not (Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll")) {
    Write-Host 'Installing the .NET hosting bundle'
    $installer = Join-Path $env:TEMP 'dotnet-hosting-win.exe'
    curl.exe --fail --silent --show-error --location --output $installer https://aka.ms/dotnet/10.0/dotnet-hosting-win.exe
    if ($LASTEXITCODE) { throw 'Cannot download the .NET hosting bundle' }
    $signature = Get-AuthenticodeSignature $installer
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
        throw 'The .NET hosting bundle has no valid signature of Microsoft'
    }
    $process = Start-Process $installer -ArgumentList '/install', '/quiet', '/norestart' -Wait -PassThru
    # 3010 means that it needs a restart at some point.
    if ($process.ExitCode -notin 0, 3010) { throw "The .NET hosting bundle failed with code $($process.ExitCode)" }
    Write-Host 'Restarting IIS'
    # IIS reads the new PATH only when it starts.
    Restart-Service WAS -Force
    Start-Service W3SVC
}
Import-Module WebAdministration

foreach ($folder in 'releases', 'logs', 'keys', 'mail', 'empty') {
    New-Item -ItemType Directory -Force (Join-Path $Root $folder) | Out-Null
}

$jwtKey = Get-PoolSetting $ApiPool 'Jwt__SigningKey'
if (-not $jwtKey) {
    $bytes = New-Object byte[] 48
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $jwtKey = [Convert]::ToBase64String($bytes)
}

$shared = @{
    ASPNETCORE_ENVIRONMENT       = 'Production'
    ConnectionStrings__Postgres  = (New-Object pscredential 'unused', $ConnectionString).GetNetworkCredential().Password
    Jwt__SigningKey              = $jwtKey
    DataProtection__KeyPath      = Join-Path $Root 'keys'
    Email__DevOutputDirectory    = Join-Path $Root 'mail'
    # Not in the release folder, because that one is replaced and read-only.
    Serilog__WriteTo__1__Name    = 'File'
    Serilog__WriteTo__1__Args__rollingInterval = 'Day'
    Serilog__WriteTo__1__Args__retainedFileCountLimit = '14'
}

$sites = @(
    @{
        Pool = $ApiPool; HostName = $ApiHost
        Settings = $shared + @{
            Serilog__WriteTo__1__Args__path = Join-Path $Root 'logs\api-.log'
            TrustedHosts__0                 = $ApiHost
            Cors__AllowedOrigins__0         = "https://$WebHost"
        }
    }
    @{
        Pool = $WebPool; HostName = $WebHost
        Settings = $shared + @{
            Serilog__WriteTo__1__Args__path = Join-Path $Root 'logs\web-.log'
            Api__ApiBaseUrl                 = "https://$ApiHost"
        }
    }
)

foreach ($site in $sites) {
    $pool = $site.Pool
    Write-Host "Configuring $pool"
    if (-not (Test-Path "IIS:\AppPools\$pool")) { New-WebAppPool $pool | Out-Null }
    Set-ItemProperty "IIS:\AppPools\$pool" managedRuntimeVersion ''
    # The background workers must run even when nobody opens the site.
    Set-ItemProperty "IIS:\AppPools\$pool" startMode AlwaysRunning
    Set-ItemProperty "IIS:\AppPools\$pool" processModel.idleTimeout ([timespan]::Zero)
    Set-PoolSetting $pool $site.Settings

    if (-not (Test-Path "IIS:\Sites\$pool")) {
        New-Website $pool -ApplicationPool $pool -PhysicalPath (Join-Path $Root 'empty') `
            -HostHeader $site.HostName -Port 443 -Ssl -SslFlags 1 | Out-Null
    }
    if ((Get-HostName $pool) -ne $site.HostName) {
        Set-WebBinding $pool -HostHeader (Get-HostName $pool) -Port 443 -PropertyName HostHeader -Value $site.HostName
    }
    $binding = Get-WebBinding $pool -Protocol https
    $binding.AddSslCertificate($CertificateThumbprint, 'My')
    Set-ItemProperty "IIS:\Sites\$pool" applicationDefaults.preloadEnabled $true

    # Read the program, and write only logs, keys and mail.
    icacls.exe $Root /grant "IIS AppPool\${pool}:(OI)(CI)RX" | Out-Null
    foreach ($folder in 'logs', 'keys', 'mail') {
        icacls.exe (Join-Path $Root $folder) /grant "IIS AppPool\${pool}:(OI)(CI)M" | Out-Null
    }
}

# Ordinary users of the server must not read the keys.
icacls.exe (Join-Path $Root 'keys') /inheritance:r /grant 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' | Out-Null
if ($LASTEXITCODE) { throw 'Cannot set the permissions of the key folder' }

Write-Output "Ready for the first release: .\Deploy-Release.ps1 -Version ... -Package ..."
