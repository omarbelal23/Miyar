# Deploying Miyar to MonsterASP.NET

The solution targets **.NET 10** (LTS, supported to November 2028). MonsterASP.NET supports .NET 8,
9, 10 and 11 on the same hosting, so nothing has to change on their side: a retargeted build is all
it takes (https://www.monsterasp.net/.NET10-Hosting/). Their recommended setup is the InProcess
hosting model with the default 32-bit application pool, which is why the workflow publishes
`--runtime win-x86`.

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
- **Uploaded photos.** Web Deploy replaces the site folder, so files written under `wwwroot/uploads` can be lost on the next deploy. Before real use, move `FileStorage__RootPath` outside the site folder (or switch `IFileStorage` to blob storage) and serve the images through the API. This is a known limitation of the current chunk, not a finished feature.

## What cannot be checked from here

Everything up to the deploy step is verified locally: the solution builds in Release, all 30 tests pass, `dotnet publish` for `win-x86` produces a runnable build, and that build starts and answers `/health` and `/api/auth/login`. The deploy step itself needs the repository, the site and the four secrets, so it can only be proven on Omar's account.
