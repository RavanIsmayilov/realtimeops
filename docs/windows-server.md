# RealtimeOps on a Windows server

The API and the website are two IIS sites on one server. PostgreSQL can run anywhere the server can reach.

```
C:\RealtimeOps
  releases\1.4.0\api, web, migrate.exe
  logs      application logs, 14 days
  keys      encrypts the webhook secrets in the database, so back it up with the database
  mail      e-mails, because no mail server is connected yet
```

Settings and secrets are environment variables of the two application pools, not files in a release. An administrator of the server can read them.

## Prepare a server

You need Windows Server 2019 or later, two DNS names, a certificate in `LocalMachine\My` that covers both, and an empty PostgreSQL database. Copy `deploy\windows` to the server and run as administrator:

```powershell
.\Install-Server.ps1 -WebHost ops.example.com -ApiHost api.ops.example.com -CertificateThumbprint <thumbprint> `
    -ConnectionString (Read-Host 'Connection string' -AsSecureString)
```

Run it again to change a host name, the certificate or the connection string.

## Release

```powershell
./deploy/windows/Build-Release.ps1 -Version 1.4.0                                   # build machine, PowerShell 7
.\Deploy-Release.ps1 -Version 1.4.0 -Package .\realtimeops-1.4.0.zip                # server
./scripts/Test-Smoke.ps1 -ApiUrl https://api.ops.example.com -WebUrl https://ops.example.com
```

`Deploy-Release.ps1` runs the database migrations, points both sites to the new folder and waits until they are healthy. If they are not, it points them back. Users lose the connection for some seconds.

To go back later, run `.\Deploy-Release.ps1 -Version 1.3.0`. Migrations are not undone, so a migration must also work with the version before it: add a column in one release, and drop the old one in the next.

## When it does not work

Run `.\Get-ServerReport.ps1` first. It shows both sites, the certificate, the disk, and the latest errors.

| You see | Likely cause | What to do |
| --- | --- | --- |
| 503 from IIS | The pool is stopped, often after five crashes in five minutes | Fix the error in the report, then `Start-WebAppPool RealtimeOps.Api` |
| 500.30 or 500.31 | The application does not start, or the .NET runtime is missing | Read the event log in the report. Run `Install-Server.ps1` again |
| 500.19 | IIS cannot read `web.config`, or the hosting bundle is missing | Run `Install-Server.ps1` again |
| 400 from the API | The host name is not trusted | Run `Install-Server.ps1` with the right `-ApiHost` |
| `/api/v1/ready` fails, `/api/v1/health` works | The database is not reachable | `Test-NetConnection <database> -Port 5432` |
| Webhooks fail with a key error | The `keys` folder was lost | Restore it from the backup |
| Certificate warning | The certificate expired | Import the new one, run `Install-Server.ps1` with its thumbprint |

## Azure DevOps

`azure-pipelines.yml` builds one release and installs the same file in test and then in production.

1. Create a pipeline from the file, and replace the `example.com` addresses.
2. Create the environments `realtimeops-test` and `realtimeops-prod`. Add each prepared server as a virtual machine resource. Its agent must run as an administrator.
3. Add an approval to `realtimeops-prod` under *Approvals and checks*.
