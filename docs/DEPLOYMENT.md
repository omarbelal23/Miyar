# Deploying Miyar to MonsterASP.NET

The solution targets **.NET 10** (LTS, supported to November 2028). MonsterASP.NET supports .NET 8,
9, 10 and 11 on the same hosting, so nothing has to change on their side: a retargeted build is all
it takes (https://www.monsterasp.net/.NET10-Hosting/). Their recommended setup is the InProcess
hosting model with the default 32-bit application pool, which is why the workflow publishes
`--runtime win-x86`.

## What is live right now

- **Site:** https://miyar.runasp.net (MonsterASP.NET, site `site119017`, Free plan, EU datacenter, .NET 10, 32-bit).
- **Repository:** https://github.com/omarbelal23/Miyar (public, `main`).
- **HTTPS:** Let's Encrypt certificate issued and renewing automatically (expires 04.03.2027).
- **Deployment:** MonsterASP's own **Git deploy** ("Build .NET app"), pointed at the repository and `main`.
  Their server pulls the commit, runs `dotnet publish` on `src/Miyar.Api/Miyar.Api.csproj`, and promotes
  the output to `/wwwroot`. On the Free plan this is manual: pull the latest commit, then "Build & publish".
- **Environment variables on the site:** `Jwt__Key` (a random 48-character key, set once in the panel) and
  `App__PublicBaseUrl=https://miyar.runasp.net`. `ASPNETCORE_ENVIRONMENT` is left at the default, which is
  `Production`, so the OpenAPI document and Scalar UI are not exposed on the live site.
- **Database on the site:** SQLite, the file `miyar.db` in the site folder, migrated and seeded on first
  start. This is the one part that should move before real use; see the caveats below.

### Why the pipeline's deploy job is not the path that was used

`ci.yml` still contains a deploy job that publishes for `win-x86` and pushes through Web Deploy. It stays
disabled (it skips itself when `WEBSITE_NAME` is missing) because the Web Deploy password would have to be
copied into a repository secret, and MonsterASP already builds straight from the repository. If he prefers
the Actions deploy, add the four secrets below and the job takes over.

## The workflow

The workflow is `.github/workflows/ci.yml`. It has two jobs:

1. **build-and-test** runs on every push and every pull request: restore, build in Release, run the 30 tests, keep the test report.
2. **deploy** runs only on a push to `main`, after the tests pass. It publishes the API for Windows hosting (`win-x86`) and uploads it through Web Deploy.

## What has to exist before the first run

| Thing | Who creates it | Why it is needed |
| --- | --- | --- |
| GitHub repository | Omar | The workflow lives in it. Name and visibility (public or private) are his call. |
| Website on MonsterASP | Omar in the Control Panel | Gives the site name and the subdomain. |
| Web Deploy enabled on that site | Omar: Control Panel -> Websites -> site -> Deploy -> Visual Studio access card -> WebDeploy = Enabled | Without it the deploy step cannot sign in. |
| SQL Server database on MonsterASP | Omar in the Control Panel | The production database. Its connection string goes into the site's app settings. |

## Repository secrets

Four secrets, copied from the Visual Studio access card:

| Secret | Example |
| --- | --- |
| `WEBSITE_NAME` | `siteXXXX` |
| `SERVER_COMPUTER_NAME` | `https://siteXXXX.siteasp.net:8172` |
| `SERVER_USERNAME` | `siteXXXX` |
| `SERVER_PASSWORD` | the Web Deploy password from the card |

## Application settings on the site (not in the repository)

Set these in the MonsterASP Control Panel, under the website's app settings. The runtime is chosen
per website on the Scripting page: ASP.NET Core 10, InProcess, 32-bit (the default):

```
ASPNETCORE_ENVIRONMENT           Production
Database__Provider               SqlServer
ConnectionStrings__SqlServer     Server=...;Database=...;User Id=...;Password=...;TrustServerCertificate=True
Jwt__Key                         <random string, at least 32 characters>
Jwt__Issuer                      Miyar
Jwt__Audience                    MiyarClients
App__PublicBaseUrl               https://<the subdomain>
```

`Jwt__Key` must not be the development key and must never be committed. The API refuses to start if the key is missing or shorter than 32 characters.

## Two things to know about this host

- **Migrations run at startup.** `Database:MigrateOnStartup` is true, so the first request after a deploy creates the tables. The database user therefore needs permission to create tables. If the host does not allow that, run `dotnet ef database update` against the production connection string once and set `Database__MigrateOnStartup` to `false`.
- **Uploaded photos and the database file.** A deploy replaces the site folder, so anything written under
  `wwwroot/uploads` and the SQLite file itself can be lost on the next "Build & publish". Before real use:
  move `FileStorage__RootPath` outside the site folder (or switch `IFileStorage` to blob storage), and move
  the database to the SQL Server that the hosting package includes. Both are configuration plus one new
  class, not a redesign.

## What cannot be checked from here

Everything up to the deploy step is verified locally: the solution builds in Release, all 30 tests pass, `dotnet publish` for `win-x86` produces a runnable build, and that build starts and answers `/health` and `/api/auth/login`. The deploy step itself needs the repository, the site and the four secrets, so it can only be proven on Omar's account.

## The database provider is pinned in web.config - do not unpin it

The hosting account hands the app a `Database__Provider=SqlServer` environment variable, left over
from the SQL Server attempt. The app's data lives in SQLite (`miyar.db`), so a process that reads
that variable cannot start at all: it dies in `MigrateAsync` with
`PlatformNotSupportedException: Microsoft.Data.SqlClient is not supported on this platform`, and IIS
answers every request with HTTP 500.30.

This stayed hidden for a day because the running process had started before that variable existed:
the site looked healthy until the first restart, and then any restart - a deploy, an idle unload, the
host's own morning recycle - took it down.

The fix is in `/wwwroot/web.config`, which belongs to us and which the publish folder does not carry,
so a deploy leaves it alone:

```xml
<aspNetCore processPath="dotnet" arguments=".\Miyar.Api.dll" hostingModel="inprocess">
  <environmentVariables>
    <environmentVariable name="Database__Provider" value="Sqlite" />
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
  </environmentVariables>
</aspNetCore>
```

If the app ever fails to start again, check this first: enable `stdoutLogEnabled="true"` in the same
file, request the site once, and read `/wwwroot/logs/stdout_*.log`.
