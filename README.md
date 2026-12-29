# Miyar (معيار)

A calibration management system for a device-maintenance operation. It replaces a paper
equipment register and a paper annual plan with one record that every screen reads from.

## Live demo

A running copy is at https://miyar-demo.runasp.net. Sign in with **demo / demo1234**.

It runs on invented sample data. The real deployment is separate and is not public.

## What it does

- **The register.** 444 devices, each with its part number, range and unit, acceptance limit,
  calibration interval, and the responsible registrar's name and record number.
- **Calibration records.** A calibration is recorded with its measurement points, readings and
  pass/fail result. The device's next due date is computed from that calibration, not from a
  paper plan, and a failed device goes out of service until it is recalibrated.
- **Certificates.** Numbered certificates print from the same record, in the lab's own three
  form layouts, each with a QR page that resolves back to the device. Certificates are voided,
  never deleted.
- **Alerts and the plan.** A device raises an alert before it falls due, so the annual plan is
  built from what is actually due rather than what was typed into it a year ago.
- **Exports.** The register, the annual plan and a period report export to Excel and PDF.
- **Arabic and English**, Arabic first, with role-based access: an administrator manages
  departments, accounts and devices across all departments; a user sees only their own
  department's devices.
- **An audit trail** of every change, written by the server, readable by the administrator.

## Stack

.NET 10 (ASP.NET Core Web API), EF Core, SQL Server, JWT authentication with roles,
a React client, GitHub Actions for CI, deployed to a live host.

## Architecture

Four projects and one dependency direction:

```
Domain  <-  Application  <-  Infrastructure  <-  Api
```

- **Domain** holds the entities and the rules that belong to them. The rule "does this device
  need calibration" lives on the entity and is computed at read time from the due date, so no
  nightly job can leave a stale status column behind.
- **Application** holds the use cases, their DTOs and the interfaces they need from the outside.
- **Infrastructure** implements those interfaces: EF Core and migrations, file storage, QR codes.
- **Api** is the HTTP edge: controllers, JWT authentication, request logging, error handling.

## Run it

Requirements: the .NET 10 SDK. There is no database server to install: the local database is
SQLite.

```bash
dotnet restore
dotnet run --project src/Miyar.Api
```

The API starts on `http://localhost:5080`. The OpenAPI document is at `/openapi/v1.json` and the
Scalar UI at `/scalar/v1`. The database file `src/Miyar.Api/miyar.db` is created and seeded on
the first run.

### Seed accounts (development only)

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

Production runs on SQL Server, selected by configuration only.

## Tests

```bash
dotnet test
```

## Scope

The deployed build runs on SQL Server and covers the full register, the annual plan, calibration
records, certificate printing with QR verification, due-date alerts, the period report and the
Excel and PDF exports. A live walkthrough is available on request.
