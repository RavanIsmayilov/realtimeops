<#
.SYNOPSIS
Checks a running installation: health, and with a login also an incident from start to end.
.EXAMPLE
./scripts/Test-Smoke.ps1 -ApiUrl https://api.ops.example.com -WebUrl https://ops.example.com
.EXAMPLE
./scripts/Test-Smoke.ps1 -ApiUrl https://localhost:5443 -WebUrl https://localhost:5444 -Email avery.chen@example.com -Password 'DevPassword!1'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [uri] $ApiUrl,
    [Parameter(Mandatory)] [uri] $WebUrl,
    [string] $Email,
    [string] $Password,
    # For the self-signed certificate of a test server.
    [switch] $SkipCertificateCheck
)

$ErrorActionPreference = 'Stop'
$request = @{ SkipCertificateCheck = $SkipCertificateCheck; TimeoutSec = 30 }

function Invoke-Api([string] $Method, [string] $Path, $Body) {
    $arguments = @{ Method = $Method; Uri = [uri]::new($ApiUrl, $Path); Headers = $script:headers }
    if ($null -ne $Body) {
        $arguments.Body = ConvertTo-Json $Body
        $arguments.ContentType = 'application/json'
    }
    Invoke-RestMethod @arguments @request
}

function Assert([string] $Name, [bool] $Condition) {
    if (-not $Condition) { throw "FAIL  $Name" }
    Write-Output "ok    $Name"
}

$headers = @{}
Assert 'the API reaches the database' ((Invoke-Api GET '/api/v1/ready').status -eq 'ready')
Assert 'the website reaches the database' ((Invoke-RestMethod ([uri]::new($WebUrl, '/health')) @request) -eq 'Healthy')
if (-not $Email) { return }

$headers = @{ Authorization = 'Bearer ' + (Invoke-Api POST '/api/v1/auth/login' @{ email = $Email; password = $Password }).accessToken }
$workspace = "/api/v1/workspaces/$((Invoke-Api GET '/api/v1/workspaces')[0].id)"
$incident = Invoke-Api POST "$workspace/incidents" @{ title = 'Smoke test'; description = 'Created by Test-Smoke.ps1'; severity = 3; affectedServiceIds = @() }
Assert "incident $($incident.incidentNumber) is created" ($incident.incidentNumber -match '^INC-\d{4}-\d{6}$')

# Reported, Investigating, Identified, Resolved, Closed
foreach ($status in 1, 2, 4, 5) {
    $incident = Invoke-Api POST "/api/v1/incidents/$($incident.id)/status" @{
        status = $status; resolutionSummary = 'Smoke test'; finalSummary = 'Smoke test'; version = $incident.version
    }
}
Assert 'the incident is resolved and closed' ($null -ne $incident.closedAtUtc)
Assert 'the dashboard loads' ($null -ne (Invoke-Api GET "$workspace/dashboard").activeIncidentCount)

$login = Invoke-WebRequest ([uri]::new($WebUrl, '/login')) -SessionVariable session @request
$form = @{ 'Input.Email' = $Email; 'Input.Password' = $Password }
foreach ($field in $login.InputFields | Where-Object { $_.type -eq 'hidden' }) { $form[$field.name] = $field.value }
$page = Invoke-WebRequest ([uri]::new($WebUrl, '/login')) -Method Post -Body $form -WebSession $session @request
Assert 'a person can sign in to the website' ($page.Content -match 'Sign out')
