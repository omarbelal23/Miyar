# Miyar (معيار)

A calibration system for a government calibration lab, built around the register the lab already
keeps and the two forms it signs.

The lab's real equipment register is in it: **444 devices** across 43 departments, with the register's
own device codes (`AR/P:01`, `CHE/P:14`), responsible names, ranges, units and calibration intervals.
An inspector records an inspection, the system issues a certificate number, moves the device's due
date, and takes a failed device out of service. Every change leaves an audit row naming who made it.

- **Live:** https://miyar.runasp.net/app/ (health: https://miyar.runasp.net/health)
- **Repository:** https://github.com/omarbelal23/Miyar
- **Tests:** 40, run on every push by `.github/workflows/ci.yml`

## What it does

- **Register.** Devices, departments and the register's own fields (device code, responsible person,
  unit, acceptance criteria, plan week, centre), searchable and scoped: a technician sees only their
  department, an administrator sees everything.
- **Inspections.** A passed inspection is the calibration event: it sets the next due date from the
  day of inspection and returns the device to service. A failed one takes the device out of service.
  Certificate numbers are sequential per year (`MIYAR-2026-000042`), and two inspectors saving at the
  same moment cannot collide: the loser takes the next free number instead of seeing an error.
- **Certificates.** A PDF per inspection with a QR code and a public verification page.
- **The two official forms.** The equipment register (ن/202/52) and the annual calibration plan
  (ن/200/52), printed from live data, 19 devices to a page, with the header block and the three
  signature blocks on every page. See `docs/printables-design.md`.
- **Dashboard.** Due soon, overdue, out of service, compliance by department and a six-month trend,
  counted in SQL rather than in memory.
- **Exports.** Excel and PDF of the inspection register with the screen's filters, and an uncapped
  CSV of the equipment register that does not need the database.
- **Backups.** A logical backup of every table, gzipped, kept for 14 days, with a restore that
  refuses to overwrite without an explicit flag, plus a catch-up that runs when the site wakes after
  being idle.
- **Accounts and safety.** 60-minute tokens carrying a security stamp that is checked on every
  request, so a password change, an email change or a deactivation ends every other session at once.
  Five failed sign-ins lock the account for a while. A device that has inspection or fault records
  cannot be deleted, and two people editing the same device cannot silently overwrite each other.

Arabic is the first language of the product and English the second, in the data, the messages and
the interface, not as a translation layer on top.

## Architecture

ASP.NET Core 10 (LTS) with Clean Architecture, EF Core, SQL Server in production and SQLite locally,
and a React + TypeScript frontend served from `/app/`.

```
src/
  Miyar.Domain/                 entities and rules, no dependencies at all
  Miyar.Application/            use cases, DTOs, interfaces; depends on Domain
  Miyar.Infrastructure/         EF Core, JWT, hashing, QR, PDF, exports, backups
  Miyar.Infrastructure.SqlServer/  the SQL Server migrations (a separate assembly on purpose)
  Miyar.Api/                    controllers, auth pipeline, DI, the React build
web/                            React + TypeScript source
tests/Miyar.Tests/              40 tests: rules, scoping, the real HTTP pipeline, both languages,
                                the PDF forms, the backups
docs/
  WALKTHROUGH.md                the code read in order, file by file
  DEPLOYMENT.md                 deployment and CI/CD
  printables-design.md          the two official forms, column by column
```

A provider needs its own migrations assembly: SQLite-dialect migrations cannot replay on SQL Server,
so `Miyar.Infrastructure.SqlServer` holds its own and pins its history table to the `miyar` schema.

## Run it

Requirements: the .NET 10 SDK and, for the frontend, Node.

```bash
dotnet restore
dotnet run --project src/Miyar.Api
```

The API starts on `http://localhost:5080` and creates and seeds a local SQLite database on first run.
The React app is built into `src/Miyar.Api/wwwroot/app` and served at `/app/`; to rebuild it:

```bash
cd web && npm install && npm run build
```

Accounts are created by an administrator; there is no public registration. The development seed
creates one administrator and three technicians so the app can be opened locally. Their passwords are
generated when the database is first seeded, written once to `src/Miyar.Api/data/seed-credentials.txt`
(gitignored, beside the database) and never printed or committed — no repository and no log ever
contains a working password. A production deployment runs with `Database:SeedOnStartup=false`.

## Main endpoints

| Method | Route | Who |
| --- | --- | --- |
| POST | `/api/auth/login` | anyone |
| GET | `/api/auth/me` | signed in |
| POST | `/api/auth/change-password`, `/api/auth/change-email` | signed in |
| GET | `/api/equipment?search=&state=&departmentId=&page=&pageSize=` | scoped by department |
| POST / PUT / DELETE | `/api/equipment` | scoped by department; delete is Admin and refuses a device with records |
| GET | `/api/equipment/export` | Admin, uncapped CSV |
| POST | `/api/inspections` | scoped by department |
| GET | `/api/inspections/export?format=xlsx\|pdf` | scoped by department, capped at 5,000 rows and says so |
| GET | `/api/inspections/{id}/certificate.pdf` | scoped by department |
| GET | `/api/printables/register`, `/api/printables/annual-plan?year=` | Admin |
| GET | `/api/dashboard` | scoped by department |
| GET / POST | `/api/backup`, `/api/backup/restore/{name}?replace=true` | Admin |
| GET | `/equipment/{qrToken}` | anyone holding the device: the page the QR opens |
| GET | `/health` | anyone |

Every response carries an `X-Correlation-ID`, and the same id appears on every log line for that
request, so a client's error message can be traced to the server log.

## Database

Local: SQLite. Production: SQL Server, selected by configuration only.

```bash
dotnet ef migrations add <Name> --project src/Miyar.Infrastructure \
  --startup-project src/Miyar.Api --output-dir Persistence/Migrations

dotnet ef migrations add <Name> --project src/Miyar.Infrastructure.SqlServer \
  --startup-project src/Miyar.Infrastructure.SqlServer --output-dir Migrations
```

## Tests

```bash
dotnet test
```

## Not built yet

- Email notifications before a due date. The settings screen and the sender exist; delivery stays
  inert until an SMTP credential is configured for the deployment.
- Refresh tokens. The access token lasts 60 minutes and a security stamp ends it immediately on a
  password change, an email change or a deactivation.
- Deleting a device that has history: refused on purpose. Archiving it is the intended path.
