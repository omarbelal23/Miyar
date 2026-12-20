# Maneuver to SQLite, Miyar to SQL Server — migration notes

Written before the switch happens. Nothing here has been executed yet.

## Why

Omar decided Miyar moves to SQL Server and Maneuver moves to SQLite, so the one free SQL Server
slot on the hosting account is freed for Miyar without buying the Premium plan. The slot is
db88978, which currently holds Maneuver's database.

## State of Maneuver's database (checked 2026-12-20, read-only)

Server db88978.databaseasp.net, database db88978, 8 MB of 1 GB, created 18 Dec 2026.

| Table | Rows |
|---|---|
| Members | 15 |
| Payments | 14 |
| Credits | 2 |
| Payouts | 3 |
| Rounds | 1 |
| Settings | 2 |
| Components | 1 |
| TotalBuys | 1 |
| __EFMigrationsHistory | 1 |
| **Total** | **40** |

- 54 columns, 4 foreign keys (Components→Rounds, Payments→Members, Payments→Rounds, Payouts→Rounds).
- No triggers, no views, no stored procedures, no computed columns.
- Every table has an `int identity` primary key; every row has `CreatedAt` and a nullable
  `DeletedAt` (soft delete). **Three rows are soft-deleted** (Members 1, Payments 1, Credits 1)
  and must be carried over, not filtered out.
- Maneuver is an EF Core application with one migration, so its schema is reproducible from code.

## Backups taken before any change

1. A manual `.bak` created on the database server on 2026-12-20
   (`db88978_custom_20.12.2026_*.bak`, 5 MB), restorable from the panel's Backups page.
2. A row-level JSON export of all nine tables, 40 rows, stored off-server in Google Drive
   (`maneuver-backup-2026-12-20.json`). Counts above were verified against the database after
   the export, table by table.

## Decision: money is stored as integer piasters

Maneuver's amounts are `decimal(18,2)`. SQLite has no decimal type: the EF Core SQLite provider
stores `decimal` as TEXT, which makes `SUM` and `ORDER BY` on amounts wrong or unavailable in SQL,
and a balance that is off by a rounding rule is a real error, not a display problem.

So on SQLite **every money column becomes an integer count of piasters** (1 EGP = 100 piasters):

- `Payments.Amount`, `Credits.Amount`, `Payouts.Amount`, `TotalBuys.Amount`,
  `Components.Cost`, `Rounds.Share`.
- Conversion on import: `CAST(ROUND(Amount * 100, 0) AS INTEGER)`.
- Conversion on display: divide by 100 at the edge, never in the database.
- Verification after the move: the sum of each money column in piasters must equal
  `ROUND(SUM(decimal amount) * 100, 0)` from the old database, to the piaster.

This is a deliberate schema change, recorded here so it is never mistaken for an accident.

## Order of operations (not started)

1. Backup (done, above).
2. Export every row, including soft-deleted ones (done: 40 rows).
3. Switch Maneuver to SQLite, reload the 40 rows, verify counts and money totals match.
4. Point Miyar at db88978 and run its migrations.
5. Keep Miyar's SQLite file untouched until SQL Server is proven working, as the fallback.

Blocked on: maneuver.runasp.net answering again (it is timing out as of 2026-12-20 22:55),
and Omar's confirmation to start.
