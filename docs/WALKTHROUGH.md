# Miyar backend: the code in reading order

Read these files in this order. Each one answers a question the previous one leaves open.
For every file: what it does, why it is written this way, and what the other option was.

---

## 1. `src/Miyar.Domain/Entities/Equipment.cs`

**What.** The device: label, part number, serial, range, accuracy, photo path, QR token,
department, calibration interval, last calibration date, due date, out-of-service flag.
Two methods: `StateAt(utcNow)` and `ApplyCalibration(...)`.

**Why.** The rule "when does a device need calibration" is the heart of the system, so it lives
in the entity, not in a controller or a SQL query. `StateAt` calculates the state at read time
from the due date. Nothing flips a column when a date passes, so nothing can go stale, and the
same rule is used by every screen.

**The alternative rejected.** A stored `Status` column updated by a nightly job. That needs a
job that can fail silently, and any screen that reads between two runs sees a wrong status.
The stored column that does exist, `NextDueAtUtc`, is stored only because the database has to
index and sort on it.

---

## 2. `src/Miyar.Domain/Entities/Department.cs` and `User.cs`

**What.** A department is the scoping unit. A user belongs to one department and has one of two
roles, `Admin` or `User`. The email is the identity: unique, validated, and what signs in. The full
name is a display name and authenticates nothing. The password is stored only as a hash.

**Why.** Scoping by department is a data rule, not a screen rule, so the model has to carry it:
`User.DepartmentId` is nullable exactly because an Admin has no department. Making that explicit
in the type means the code that scopes queries has one obvious thing to check.

**The alternative rejected.** One role with permission flags. Two roles are what the system
actually has today, and a permission table nobody asked for would be invented complexity.

---

## 3. `src/Miyar.Domain/Common/DomainExceptions.cs`

**What.** `NotFoundException`, `ForbiddenException`, `ConflictException`, `ValidationException`,
`UnauthorizedException`.

**Why.** The domain says "this is not allowed" in its own words. It never mentions HTTP. One
middleware later turns each of these into a status code, so the mapping exists in one place.

**The alternative rejected.** Returning `IActionResult` from services, or throwing
`HttpResponseException`. Both pull the web framework into the business rules, and then the rules
cannot be tested or reused without it.

---

## 4. `src/Miyar.Application/Abstractions/IApplicationDbContext.cs`

**What.** Three `DbSet`s and `SaveChangesAsync`. That is the whole database contract the
application layer sees.

**Why.** The application layer must not know whether the data sits in SQLite, SQL Server or
something else. This interface is the seam. It also keeps the number of abstractions small:
EF Core is already a repository and a unit of work, so wrapping it again would double the code
and hide the query language for no gain.

**The alternative rejected.** A repository per entity with `GetById`, `Add`, `Update`. That is
a lot of files that all say the same thing, and it hides `Include`, projections and filters,
which are exactly what the department scoping needs.

---

## 5. `src/Miyar.Application/Common/QueryExtensions.cs`

**What.** `VisibleTo(this IQueryable<Equipment>, ICurrentUser)` and the same for departments.

**Why.** This is the one place that decides what a user may see. Every equipment query passes
through it, so a new endpoint cannot forget the rule. A user with no department gets nothing,
not everything.

**The alternative rejected.** EF Core global query filters. They are invisible: a reader of a
service has no idea a filter was applied, and the filter needs the current user inside the
`DbContext`, which couples the context to the web request. Here the rule is one readable line in
the service that uses it.

---

## 6. `src/Miyar.Application/Devices/EquipmentService.cs`

**What.** List with search, state filter and paging; get by id; get by QR token; create; update;
delete; image upload; QR payload and PNG.

**Why.** Every method that reads or writes goes through `VisibleTo` or an explicit
`CanSee(departmentId)` check. Writes additionally force the department: a normal user filing a
device into another department gets 403 even if they send that department's id in the body.
Uniqueness (label, serial) is checked here so the user gets a clear message; the database unique
indexes are the guarantee underneath.

**The alternative rejected.** Trusting the department id in the request body and relying on the
frontend to send the right one. The API is the security boundary, not the screen.

---

## 7. `src/Miyar.Application/Auth/AuthService.cs`

**What.** Login, change own password, and "who am I".

**Why.** Wrong password and unknown username return the same message, so the endpoint cannot be
used to find out which usernames exist. A disabled account gets its own message, because the
person needs to know to call the administrator. The password hash is verified through
`IPasswordHasher`, never compared as text.

**The alternative rejected.** Telling the caller "this username does not exist". It is friendlier
and it leaks the user list.

---

## 8. `src/Miyar.Infrastructure/Persistence/MiyarDbContext.cs` + `Configurations/`

**What.** The EF Core context, three entity configurations, and `SaveChangesAsync` stamping
`CreatedAtUtc` / `UpdatedAtUtc`.

**Why.** Table names, column lengths, unique indexes and delete behaviour are set in one small
file per entity instead of one growing `OnModelCreating`. `DeleteBehavior.Restrict` on both
relationships means deleting a department can never cascade into deleting people or devices by
accident. Audit stamps are set in one place so no code path can forget them.

**The alternative rejected.** Data annotations on the entities. They put database concerns into
the domain layer and cannot express a unique index with a filter.

---

## 9. `src/Miyar.Infrastructure/Identity/JwtTokenService.cs`

**What.** Builds the signed JWT: user id, username, role, and the department id and name.

**Why.** The department travels inside the token, so scoping a request needs no database read.
The token is signed with a symmetric key that comes from configuration, and the API refuses to
start if that key is missing or short.

**The alternative rejected.** A session stored on the server. It needs a session store, and it
stops being stateless behind more than one server.

**Known limit.** The token cannot be revoked before it expires (8 hours). Refresh tokens and
revocation are not built yet; that is a later chunk.

---

## 10. `src/Miyar.Api/Services/CurrentUserService.cs`

**What.** Reads the current user out of the validated claims.

**Why.** The application layer asks "who is this and which department", and this is the only
class that knows the answer comes from `HttpContext`. Nothing in a request body can change it.

**The alternative rejected.** Passing the department id as a parameter through every service
call. Every caller would then be responsible for filling it, and one mistake leaks data.

---

## 11. `src/Miyar.Api/Program.cs`

**What.** Registers every layer, chooses the database provider, configures JWT validation,
Swagger with a bearer field, the middleware, and runs migrations and the seed on startup.

**Why.** This file is the composition root: the only place where the layers are wired together.
Above it, nothing knows about the concrete implementations. The provider is chosen by
configuration, so the same build runs on SQLite locally and SQL Server in production.

**The alternative rejected.** A separate `Startup.cs` plus extension methods per layer. That is
more ceremony for a project this size; if it grows, the registration blocks move out unchanged.

---

## 12. The middleware pipeline: `src/Miyar.Api/Middleware/`

Three middlewares, in this order, and the order is the whole point.

### 12a. `CorrelationIdMiddleware` (outermost)

**What.** Reads `X-Correlation-ID` from the request (or generates a 32-character id), stores it in
`HttpContext.Items`, writes it back on the response, and opens a log scope so every line written
while that request runs carries `CorrelationId:<value>`.

**Why outermost.** It has to be the first thing that runs and the last thing that finishes, so the
id exists for everything inside it, and so it is on the response even when the request is rejected
early or throws. An incoming value is only accepted up to 64 characters: a header is user input.

### 12b. `RequestLoggingMiddleware`

**What.** One line per request: method, path, status code, elapsed milliseconds, user id. The path
is logged without the query string, and no body is ever logged.

**Why here, outside the exception handler.** A request that ends in a 404 or a 409 does not throw
all the way out: the exception handler inside turns it into a response. If logging sat inside the
handler, it would only see the exception and would record 500 for a request that actually answered
404. Sitting outside, it logs the status the response really has.

**Why it still knows the user.** Authentication runs further in, but it fills `HttpContext.User`
on the same context, and this middleware reads the user after the inner pipeline returns. That is
why the user id can be logged without moving logging inside authentication, where it would miss
the 401s that authentication itself produces.

### 12c. `ExceptionHandlingMiddleware`

**What.** Turns the five domain exceptions into 400/401/403/404/409 problem responses, hides the
details of an unexpected error behind a generic message, and puts the correlation id back after it
clears the response.

**Why inside the other two.** It has to catch what the controllers and authentication throw, and
it must not be so far out that it loses the id or the log line.

**Why middleware and not a filter, or try/catch in each controller.** A filter only covers MVC. An
exception thrown by authentication, by the authorization pipeline or by model binding would escape
it. Middleware wraps the whole request, including the parts before the controller is ever chosen.
Try/catch in every controller would repeat the same five-case mapping twenty times and would be
forgotten in the twenty-first.

**The alternative rejected for all three.** `app.UseExceptionHandler` with a handler per exception
type, `IApplicationBuilder.UseSerilogRequestLogging`, or an action filter for logging. Each covers
less of the request than middleware does, and the logging ones add a dependency for something
that is thirty lines here.

### What the tests prove about this order

`tests/Miyar.Tests/ApiPipelineTests.cs` boots the real `Program.cs` and checks the observable
result: every response carries an id, two requests get different ids, an incoming id is kept, and a
404 produced by the exception handler still carries the id and the `application/problem+json`
content type. That last one is the test that fails if the handler stops restoring the header after
clearing the response.

---

## 12d. `src/Miyar.Application/Localization/` and `src/Miyar.Api/Services/LanguageContext.cs`

**What.** `MessageKeys` lists every message the system writes as a key. `Messages` holds the Arabic
and English text for each key in one table, plus the state and role labels in both languages.
`LanguageContext` reads `Accept-Language` and answers `Ar` or `En`, defaulting to Arabic.

**Why keys and not sentences.** A service must not decide a language, and it must not contain a
sentence that a translator has to find inside code. It throws
`new ValidationException(MessageKeys.EquipmentLabelTaken, label)`; the middleware renders it. The
same throw serves both languages, and the tests can assert on the key instead of on prose.

**Why the data carries both languages too.** A message is rendered for one reader, but a department
name is data: the React app may show both at once, or switch without a round trip. So the DTO
carries `nameAr` and `nameEn`, `stateAr` and `stateEn`, `roleAr` and `roleEn`, and the machine value
(`state`, `role`) stays as an untranslated enum name for the client to branch on.

**The alternative rejected.** Resx files with satellite assemblies, or a translation service behind
an interface. Resx is the framework answer for a UI that ships in many languages; here there are
two, the table is one readable file, and the keys double as the test assertions. If the product
grows past two languages, `Messages` is the one file that changes.

## 12e. `src/Miyar.Api/Pages/EquipmentCardPage.cs`

**What.** The HTML page a phone opens after scanning a device QR code: label, part number, serial,
range, accuracy, department, calibration state, last calibration and next due date. Arabic by
default with `dir="rtl"`, English with `?lang=en` and `dir="ltr"`.

**Why server-rendered HTML with no JavaScript.** The scanner is a phone camera opening a URL. A
page that needs a frontend build, a login or a JavaScript bundle would fail exactly where the QR is
supposed to help: a technician standing in front of a device.

**Why it is public, and what it does not show.** The code is printed on the device, so anyone
holding the device can scan it. The page therefore shows only what is written on the device plus
its calibration state: no accounts, no history, no internal ids. The QR token is a random
32-character value, so the page cannot be enumerated. The full record still needs a login.

**The alternative rejected.** Requiring a login before the page renders, or pointing the QR at the
React app. The first defeats the purpose on a shared phone; the second makes the printed code
depend on a frontend route that does not exist yet.

## 13. `src/Miyar.Api/Controllers/EquipmentController.cs`

**What.** The HTTP surface for devices, including `scan/{qrToken}` and `qr.png`.

**Why.** Controllers only translate HTTP into a service call: bind, call, return. The admin-only
actions are marked `[Authorize(Roles = "Admin")]`, and the service checks the same rule again,
because a route attribute is easy to copy wrong and a service check is not.

**The alternative rejected.** Minimal APIs for everything. They are shorter, but with 20
endpoints and role rules, named controllers keep the routing table readable.

---

## 14. `src/Miyar.Infrastructure/Persistence/Migrations/`

**What.** `InitialCreate`: the three tables, their indexes and foreign keys.

**Why.** The schema is generated from the model, so the model is the source of truth and the
migration is the record of how the database got there. It is committed, because production gets
the same migration through `MigrateOnStartup`.

**The alternative rejected.** `EnsureCreated()` in production. It cannot evolve a schema, and it
leaves no history of what changed.

---

## 15. `tests/Miyar.Tests/`

**What.** 30 tests: login by email, department scoping, QR scoping, uniqueness, the calibration
date rule, password change, the message table in both languages, five that boot the real HTTP
pipeline for the correlation id and the problem shape, and four that check the bilingual behaviour
through the API and the QR page.

**Why.** Each test runs against a real SQLite database, so the EF model and the LINQ are actually
exercised. The scoping tests are the important ones: they are the tests that fail if someone
later removes a `VisibleTo` call.

**The alternative rejected.** Mocking the `DbContext`. It would test the mocks, not the queries.

---

## The request path, end to end

`POST /api/equipment` with a technician's token:

1. `Program.cs` has already registered JWT bearer authentication. The token is validated: signature, issuer, audience, expiry.
2. `CurrentUserService` reads the id, role and department id from the claims.
3. `EquipmentController.Create` binds the body and calls `EquipmentService.CreateAsync`.
4. The service validates the fields, resolves the department (a technician is forced to their own), checks label and serial uniqueness, creates the entity with a new random QR token, and saves.
5. `MiyarDbContext.SaveChangesAsync` stamps the timestamps, and the unique indexes are enforced by the database.
6. The service re-reads the row through `GetAsync`, which applies the visibility rule, and returns the DTO.
7. The controller returns 201 with a `Location` header pointing at `GET /api/equipment/{id}`.
