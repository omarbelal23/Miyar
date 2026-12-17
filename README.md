# Miyar (معيار)

Calibration management for a government device-maintenance department.
A lab technician logs in, sees only their own department's devices, and records calibrations;
an administrator manages departments, accounts and devices across all departments, and every
device carries a QR code that opens it on a phone.

This repository is the **backend** (ASP.NET Core 10 on .NET 10 LTS, Clean Architecture, EF Core).
The React frontend is not built yet.

- Live: https://miyar.runasp.net (health: https://miyar.runasp.net/health)
- Repository: https://github.com/omarbelal23/Miyar
- CI runs the build and the 30 tests on every push (`.github/workflows/ci.yml`).

## Run it

Requirements: the .NET 10 SDK only. No database server to install: the local database is SQLite.

.NET 10 is the current LTS (supported to November 2028). .NET 8 and .NET 9 reached end of support
on 10 November 2026, so this solution does not target them.

```bash
dotnet restore
dotnet run --project src/Miyar.Api
```

The API starts on `http://localhost:5080`. The OpenAPI document is at `/openapi/v1.json` and the
Scalar API UI at `/scalar/v1`.
The database file `src/Miyar.Api/miyar.db` is created and seeded on the first run.

### Seed accounts (development only)

The email address is the identity: it is unique, it is validated, and it is what signs in.
The full name is only a display name.

| Email | Password | Role | Department |
| --- | --- | --- | --- |
| `admin@miyar.local` | `Admin@12345` | Admin | all departments |
| `ahmed.samir@miyar.local` | `User@12345` | User | Electrical Lab |
| `mona.adel@miyar.local` | `User@12345` | User | Pressure Lab |
| `hassan.fouad@miyar.local` | `User@12345` | User | Torque Lab |

```bash
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"email":"ahmed.samir@miyar.local","password":"User@12345"}' | jq -r .accessToken)

curl -s http://localhost:5080/api/equipment -H "Authorization: Bearer $TOKEN" | jq
```

## Endpoints in this chunk

| Method | Route | Who |
| --- | --- | --- |
| POST | `/api/auth/login` | anyone |
| GET | `/api/auth/me` | signed in |
| POST | `/api/auth/change-password` | signed in |
| GET | `/api/departments` | Admin: all, User: own only |
| GET | `/api/departments/{id}` | same rule |
| POST / PUT / DELETE | `/api/departments` | Admin |
| GET | `/api/users` | Admin |
| GET | `/api/users/{id}` | Admin |
| POST | `/api/users` | Admin |
| PUT | `/api/users/{id}` | Admin |
| POST | `/api/users/{id}/reset-password` | Admin |
| GET | `/api/equipment?search=&state=&departmentId=&page=&pageSize=` | scoped by department |
| GET | `/api/equipment/{id}` | scoped by department |
| GET | `/api/equipment/scan/{qrToken}` | scoped by department |
| POST | `/api/equipment` | User: own department only, Admin: any |
| PUT | `/api/equipment/{id}` | scoped by department |
| DELETE | `/api/equipment/{id}` | Admin |
| POST | `/api/equipment/{id}/image` | scoped by department |
| GET | `/api/equipment/{id}/qr` | scoped by department |
| GET | `/api/equipment/{id}/qr.png` | scoped by department |
| GET | `/health` | anyone |
| GET | `/equipment/{qrToken}` | anyone holding the device: the page the QR opens |

`state` accepts `InService`, `DueSoon`, `Overdue`, `OutOfService`. "Due soon" means due within
30 days. The state is calculated from `NextDueAtUtc` and `IsOutOfService` at read time.

Every response carries an `X-Correlation-ID` header. Send one and it is kept; send none and the
API generates one. The same id appears on every log line for that request, so a failed request can
be traced from the client's error message to the server log.

## Arabic and English

The product is Arabic-first and English-second, and both are real:

- **Data carries both languages.** A department has `nameAr` and `nameEn`; a device has `state`
  (the machine value), `stateAr` and `stateEn`; a user has `role`, `roleAr` and `roleEn`. A client
  shows the one it wants without translating anything itself.
- **Messages follow the caller.** Every message the system writes is a key in
  `Miyar.Application/Localization/MessageKeys.cs` with Arabic and English text in `Messages.cs`.
  A service throws the key; the API renders the text in the request's language.
  `Accept-Language` decides it, and **Arabic is the default** when the header is missing or
  unknown, because this is an Arabic-first system. `Accept-Language: en` switches a request to
  English. Error responses say which language they came back in (`"language": "ar"`).
- **The QR page speaks both.** `/equipment/{qrToken}` renders right-to-left Arabic by default and
  left-to-right English with `?lang=en`, and it shows both the Arabic and English department name
  in the one page it renders.

## Structure

```
src/
  Miyar.Domain/          entities and rules, no dependencies at all
  Miyar.Application/     use cases, DTOs, interfaces; depends on Domain
  Miyar.Infrastructure/  EF Core, JWT, hashing, QR, file storage; depends on Application
  Miyar.Api/             controllers, auth pipeline, DI; depends on Application + Infrastructure
tests/
  Miyar.Tests/           30 tests: rules, scoping, the real HTTP pipeline, both languages
docs/
  WALKTHROUGH.md         the code read in order, file by file
  DEPLOYMENT.md          MonsterASP.NET deployment and CI/CD
```

## Database

Local: SQLite (`Database:Provider = Sqlite`).
Production: SQL Server (`Database:Provider = SqlServer`), selected by configuration only.

```bash
# add a migration after changing the model
dotnet ef migrations add <Name> \
  --project src/Miyar.Infrastructure \
  --startup-project src/Miyar.Api \
  --output-dir Persistence/Migrations

# apply it
dotnet ef database update --project src/Miyar.Infrastructure --startup-project src/Miyar.Api
```

## Tests

```bash
dotnet test
```

## What is not built yet

- Inspections (recording a calibration, certificate number and lab, PDF certificate, the Out of
  Service transition from a failed result).
- Notifications (a week and a day before the due date, in-app and by email) and the SMTP settings screen.
- Admin dashboard numbers, monthly compliance PDF report, Excel/PDF export.
- Reports/issues raised by employees, activity log, certificate files.
- The React frontend and its language switch. The API side of both languages is done (above), and
  the QR page is built; the React app that consumes them is not.
- Refresh tokens and token revocation. The access token lasts 8 hours and cannot be revoked before it expires.
