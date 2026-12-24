# Names and helpers of the scripts in this folder. They run in Windows PowerShell 5.1.
$ApiPool = 'RealtimeOps.Api'
$WebPool = 'RealtimeOps.Web'
$Apps = @(
    @{ Pool = $ApiPool; Folder = 'api'; HealthPath = '/api/v1/ready' }
    @{ Pool = $WebPool; Folder = 'web'; HealthPath = '/health' }
)

# Settings are environment variables of the application pool, so they stay when a release is replaced.
function Get-PoolFilter([string] $Pool) {
    "system.applicationHost/applicationPools/add[@name='$Pool']/environmentVariables"
}

function Get-PoolSetting([string] $Pool, [string] $Name) {
    (Get-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' `
        -Filter "$(Get-PoolFilter $Pool)/add[@name='$Name']" -Name value -ErrorAction SilentlyContinue).Value
}

function Set-PoolSetting([string] $Pool, [hashtable] $Settings) {
    $filter = Get-PoolFilter $Pool
    Clear-WebConfiguration -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $filter
    foreach ($name in $Settings.Keys) {
        Add-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $filter -Name '.' `
            -Value @{ name = $name; value = $Settings[$name] }
    }
}

function Get-HostName([string] $Pool) {
    # bindingInformation is ADDRESS:PORT:HOST
    (Get-WebBinding $Pool -Protocol https).bindingInformation.Split(':')[-1]
}

# Asks this server and not the load balancer. The certificate check would fail for a test certificate.
function Test-Health($App) {
    $hostName = Get-HostName $App.Pool
    curl.exe --silent --fail --insecure --max-time 10 --output NUL `
        --resolve "${hostName}:443:127.0.0.1" "https://$hostName$($App.HealthPath)"
    $LASTEXITCODE -eq 0
}
