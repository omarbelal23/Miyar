using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using System.Threading.RateLimiting;
using Miyar.Application.Inspections;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Miyar.Api.Middleware;
using Miyar.Api.Pages;
using Miyar.Api.Services;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Auth;
using Miyar.Application.Departments;
using Miyar.Application.DeviceTypes;
using Miyar.Application.Settings;
using Miyar.Application.Devices;
using Miyar.Application.Imports;
using Miyar.Application.Planning;
using Miyar.Application.Dashboard;
using Miyar.Application.Audit;
using Miyar.Application.Faults;
using Miyar.Infrastructure.Certificates;
using Miyar.Application.Localization;
using Miyar.Application.Users;
using Miyar.Infrastructure.Identity;
using Miyar.Infrastructure.Links;
using Miyar.Infrastructure.Persistence;
using Miyar.Infrastructure.Qr;
using Miyar.Infrastructure.Storage;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
Miyar.Application.Common.OrgIdentity.Configure(
    configuration.GetSection("Org:LetterheadAr").Get<string[]>(),
    configuration.GetSection("Org:LetterheadEn").Get<string[]>(),
    configuration.GetSection("Org").Exists() ? configuration["Org:Logo"] ?? string.Empty : null);

// ---------- Layers ----------
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DepartmentService>();
builder.Services.AddScoped<Miyar.Application.Standards.ReferenceStandardService>();
builder.Services.AddScoped<DeviceTypeService>();
builder.Services.AddScoped<LabProfileService>();
builder.Services.AddScoped<Miyar.Infrastructure.Certificates.DeviceRecordPdfService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<EquipmentService>();
builder.Services.AddScoped<InspectionService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<Miyar.Application.Reports.ReportsService>();
builder.Services.AddSingleton<IPeriodExport, Miyar.Infrastructure.Reports.PeriodExportService>();
builder.Services.AddScoped<FaultService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<InventoryImporter>(sp =>
{
    var environment = sp.GetRequiredService<IWebHostEnvironment>();

    return new InventoryImporter(sp.GetRequiredService<IApplicationDbContext>())
    {
        MappingPath = Path.Combine(environment.ContentRootPath, "Data")
    };
});
builder.Services.AddScoped<AnnualPlanService>();
builder.Services.Configure<Miyar.Infrastructure.Backups.BackupOptions>(builder.Configuration.GetSection(Miyar.Infrastructure.Backups.BackupOptions.SectionName));
builder.Services.AddScoped<Miyar.Infrastructure.Backups.BackupService>();
builder.Services.AddHostedService<Miyar.Infrastructure.Backups.NightlyBackupService>();
builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();

// Stored credentials are encrypted with the host's data protection keys. If the key ring is ever
// lost, the saved SMTP password reads back as empty and the admin re-enters it: the app still runs.
builder.Services
    .AddDataProtection()
    .SetApplicationName("Miyar");
builder.Services.AddSingleton<ICertificatePdf, CertificatePdfService>();

builder.Services.AddScoped<IPasswordHasher, PasswordHasherAdapter>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<IQrCodeService, QrCodeService>();
builder.Services.AddScoped<IAppLinkBuilder, Miyar.Api.Services.PublicAddressLinkBuilder>();
builder.Services.AddSingleton<IInspectionExport, Miyar.Infrastructure.Exports.InspectionExportService>();
builder.Services.AddScoped<Miyar.Application.Printables.PrintablesService>();
builder.Services.AddSingleton<Miyar.Application.Abstractions.ILabFormPdf, Miyar.Infrastructure.Printables.LabFormPdfService>();
builder.Services.AddSingleton<Miyar.Infrastructure.Certificates.CalibrationFormPdfService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<DbSeeder>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUserService>();
builder.Services.AddScoped<ILanguageContext, LanguageContext>();

// ---------- Database ----------
// One context, two providers. SQLite runs locally with no server to install;
// SQL Server is the production target and is selected by configuration only.
var provider = configuration["Database:Provider"] ?? "Sqlite";

builder.Services.AddDbContext<MiyarDbContext>(options =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        // SQL Server migrations live in their own assembly: a migration generated for SQLite
        // cannot be replayed on SQL Server, so the two providers keep separate sets.
        options.UseSqlServer(
            configuration.GetConnectionString("SqlServer"),
            sql =>
            {
                sql.MigrationsAssembly("Miyar.Infrastructure.SqlServer");
                // EF otherwise looks for the history table in the connection's default schema (dbo),
                // where the other application's history lives, and re-runs our migration.
                sql.MigrationsHistoryTable("__EFMigrationsHistory", MiyarDbContext.SqlServerSchema);
            });
    }
    else
    {
        var sqlite = SqlitePath.Resolve(configuration.GetConnectionString("Sqlite"), builder.Environment.ContentRootPath);
        options.UseSqlite(sqlite);

        // Say which file the app opened. A register that silently points at a different database
        // file is a register that loses its data without an error, so the path goes in the log.
        Console.WriteLine($"[miyar] sqlite file: {new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(sqlite).DataSource}");
    }
});

builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<MiyarDbContext>());

// ---------- Authentication ----------
var jwtSection = configuration.GetSection(JwtOptions.SectionName);
builder.Services.Configure<JwtOptions>(jwtSection);

var jwt = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Set it in appsettings.Development.json or as an environment variable.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

// The validation parameters are built from IOptions, not from the key read above, so there is
// exactly one source of truth for the signing key: whatever the final configuration says.
// It also lets a test host override the key and still get tokens that validate.
builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
    {
        var settings = jwtOptions.Value;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = settings.Issuer,
            ValidAudience = settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

// ---------- Web ----------
builder.Services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Arabic text is returned as Arabic, not escaped as \u0645... sequences.
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Miyar API";
        document.Info.Version = "v1";
        document.Info.Description = "Calibration management for a government device-maintenance department.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste the access token returned by /api/auth/login."
        };

        return Task.CompletedTask;
    });
});

// The public verify page is anonymous by design, so a stranger could hammer it with guessed
// numbers and codes. This is the second wall behind the printed code: 40 checks a minute from one
// address is far more than anyone reading paper needs, and it slows a script to nothing.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("verify", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 40,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "text/html; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(CertificateVerifyPage.RenderTooMany(Language.Ar), token);
    };
});

var app = builder.Build();

// The site sits behind a proxy that terminates TLS. Without this the request looks like plain
// http on an internal address, and any link built from the request would be wrong.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor
        | ForwardedHeaders.XForwardedProto
        | ForwardedHeaders.XForwardedHost
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

// ---------- Pipeline ----------
// The order below is not cosmetic; each middleware depends on the ones around it.
// 1. CorrelationId      outermost, so every response carries the id, and the exception handler
//                       below can put the id back after it clears a failed response.
// 2. RequestLogging     outside the exception handler, so it logs the status the handler finally
//                       wrote (404, 409, ...) instead of the exception itself. It still reads the
//                       user id, because authentication has filled HttpContext.User by the time
//                       the request comes back out through it.
// 3. ExceptionHandling  inside both, so it can turn an exception into a problem response while
//                       still being logged and still carrying the correlation id.
// 4. Authentication     fills HttpContext.User before anything that reads it runs.
// 5. Authorization      decides, then the controllers run.
// A nightly timer does not survive an unloaded process, and this host unloads idle sites. Any
// request that finds the newest backup older than a day starts one in the background, so the
// site catches up the moment someone opens it instead of waiting for a night that never runs.
app.Use(async (context, next) =>
{
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = context.RequestServices.CreateScope();
                var backups = scope.ServiceProvider.GetRequiredService<Miyar.Infrastructure.Backups.BackupService>();
                await backups.CreateIfDueAsync(TimeSpan.FromHours(6), CancellationToken.None);
            }
            catch
            {
                // The nightly loop still runs; a failed catch-up must not break a request.
            }
        });
    }

    await next();
});

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// The API documentation is not published on the public site. It is available in Development and
// can be switched on per environment with Api:ExposeDocs=true (a client evaluating the API gets it
// deliberately, not by default). The landing page only links to it when it is on.
var exposeDocs = app.Configuration.GetValue("Api:ExposeDocs", app.Environment.IsDevelopment());
if (exposeDocs)
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// "/app" without the trailing slash is not a directory request, so UseDefaultFiles leaves it alone
// and it would 404. Send it to "/app/". This is an exact path comparison on purpose: endpoint
// routing treats "/app" and "/app/" as the same route, so a mapped route here would redirect
// "/app/" to itself and loop.
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/app")
    {
        context.Response.Redirect("/app/", permanent: false);
        return;
    }

    await next();
});

// The database file lives next to the app, and the static file middleware is what would hand it
// over if its extension ever became servable. This refuses those paths outright, before anything
// looks at the disk, so the file can never be downloaded however the server is configured.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;

    if (path.EndsWith(".db", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(".db-shm", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(".db-wal", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(".sqlite", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});

// The React app lives in wwwroot/app. UseDefaultFiles must run before UseStaticFiles: it rewrites
// a directory request such as /app/ to /app/index.html, and UseStaticFiles is what then serves it.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // A phone that opens the app from its own cache can hold an index.html from before a deploy,
    // and that shell points at a bundle whose name has changed, so the app opens to nothing until
    // somebody reloads. The shell is therefore never stored, and the hashed files never expire:
    // a name that carries its own hash cannot go stale.
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path.Value ?? string.Empty;
        var headers = context.Context.Response.Headers;

        if (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "no-cache, no-store, must-revalidate";
            headers.Pragma = "no-cache";
            headers.Expires = "0";
        }
        else if (path.Contains("/assets/", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }
});
app.UseAuthentication();
app.UseMiddleware<Miyar.Api.Middleware.SecurityStampMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "miyar-api", utc = DateTime.UtcNow }))
   .AllowAnonymous();

// The root. An API that answers 404 at "/" looks broken, and the product has to introduce
// itself in Arabic first. It is one server-rendered page, not a frontend.
// The bare domain is the app. Nobody types a URL to read a card about the product: the link he
// sends people has to land in Miyar, and the app itself sends a signed-out visitor to the login.
// The QR route and /verify/ keep their own addresses, because the stickers on the devices and the
// paper that carries a certificate number point at them.
app.MapGet("/", () => Results.Redirect("/app/", permanent: false))
   .AllowAnonymous();

// The page a phone opens when it scans a device QR code. It is public on purpose: the code is
// printed on the device, and the page shows only what is written on the device plus its state.
app.MapGet("/equipment/{qrToken}", async (
        string qrToken,
        string? lang,
        EquipmentService equipment,
        ILanguageContext language,
        CancellationToken cancellationToken) =>
    {
        // Arabic by default on the page a phone opens; ?lang=en switches it.
        var chosen = lang?.Trim().ToLowerInvariant() == "en" ? Language.En : Language.Ar;

        try
        {
            var card = await equipment.GetPublicCardAsync(qrToken, cancellationToken);
            return Results.Content(EquipmentCardPage.Render(card, chosen), "text/html; charset=utf-8");
        }
        catch (Miyar.Domain.Common.NotFoundException)
        {
            return Results.Content(
                EquipmentCardPage.RenderNotFound(qrToken, chosen),
                "text/html; charset=utf-8",
                statusCode: StatusCodes.Status404NotFound);
        }
    })
   .AllowAnonymous();

// The page the printed certificate points at. Public on purpose: the certificate is a sheet of
// paper handed to a customer or a government office, and whoever holds it must be able to check
// it without an account. It shows only what is printed on the certificate.
app.MapGet("/verify/{certificateNumber}", async (
        string certificateNumber,
        string? k,
        string? lang,
        InspectionService inspections,
        IConfiguration configuration,
        CancellationToken cancellationToken) =>
    {
        var chosen = lang?.Trim().ToLowerInvariant() == "en" ? Language.En : Language.Ar;

        // The number alone opens nothing. Without the code printed on the paper, the page answers
        // exactly as it does for a number that was never issued, so walking the sequence tells a
        // stranger nothing about how many certificates this lab has signed.
        var secrets = VerifyCode.SecretsFrom(
            configuration["App:VerifyCodeSecret"],
            configuration["App:VerifyCodeSecretPrevious"],
            configuration["Jwt:Key"]);

        try
        {
            var certificate = await inspections.GetPublicCertificateAsync(certificateNumber, cancellationToken);

            if (!VerifyCode.Matches(
                    certificate.CertificateNumber,
                    null,
                    certificate.InspectedAtUtc,
                    secrets,
                    k))
            {
                return Results.Content(
                    CertificateVerifyPage.RenderNotFound(certificateNumber, chosen),
                    "text/html; charset=utf-8",
                    statusCode: StatusCodes.Status404NotFound);
            }

            var pages = 1;
            var templateCode = string.Empty;

            try
            {
                var form = await inspections.GetFormDataByCertificateAsync(certificateNumber, cancellationToken);
                templateCode = form.TemplateCode;
                pages = templateCode is "F/AD.P/11/03" or "F/AD.P/11/01" ? 2 : 1;
            }
            catch (Miyar.Domain.Common.NotFoundException)
            {
                pages = 1;
            }

            return Results.Content(
                CertificateVerifyPage.Render(certificate, chosen, DateTime.UtcNow, pages, k ?? string.Empty),
                "text/html; charset=utf-8");
        }
        catch (Miyar.Domain.Common.NotFoundException)
        {
            return Results.Content(
                CertificateVerifyPage.RenderNotFound(certificateNumber, chosen),
                "text/html; charset=utf-8",
                statusCode: StatusCodes.Status404NotFound);
        }
    })
   .AllowAnonymous()
   .RequireRateLimiting("verify");

// The printed pages themselves, for the verification page. Same wall as the page: the code printed
// on the paper, or the request answers as if the certificate did not exist.
app.MapGet("/verify/{certificateNumber}/page/{index:int}.png", async (
        string certificateNumber,
        int index,
        string? k,
        InspectionService inspections,
        Miyar.Infrastructure.Certificates.CalibrationFormPdfService pdf,
        IConfiguration configuration,
        CancellationToken cancellationToken) =>
    {
        var secrets = VerifyCode.SecretsFrom(
            configuration["App:VerifyCodeSecret"],
            configuration["App:VerifyCodeSecretPrevious"],
            configuration["Jwt:Key"]);

        try
        {
            var certificate = await inspections.GetPublicCertificateAsync(certificateNumber, cancellationToken);

            if (!VerifyCode.Matches(certificate.CertificateNumber, null, certificate.InspectedAtUtc, secrets, k))
            {
                return Results.NotFound();
            }

            var form = await inspections.GetFormDataByCertificateAsync(certificateNumber, cancellationToken);
            var images = pdf.RenderPageImages(form);

            if (index < 1 || index > images.Count)
            {
                return Results.NotFound();
            }

            return Results.File(images[index - 1], "image/png");
        }
        catch (Miyar.Domain.Common.NotFoundException)
        {
            return Results.NotFound();
        }
    })
   .AllowAnonymous()
   .RequireRateLimiting("verify");

app.UseRateLimiter();

// ---------- Migrate and seed on startup ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MiyarDbContext>();

    if (configuration.GetValue("Database:MigrateOnStartup", true))
    {
        // A database that has never been touched is built from the model and then stamped with the
        // full migration list. The migration chain cannot build a fresh database on its own: one
        // migration alters a table that a later one creates, which the live database never noticed
        // because its table was already there. Stamping the history keeps every existing database
        // and its recorded history exactly as it is, and gives a new install the schema the model
        // describes.
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();

        if (applied.Count == 0)
        {
            await db.Database.EnsureCreatedAsync();

            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS \"__EFMigrationsHistory\" (\"MigrationId\" TEXT NOT NULL CONSTRAINT \"PK___EFMigrationsHistory\" PRIMARY KEY, \"ProductVersion\" TEXT NOT NULL);");

            foreach (var migration in db.Database.GetMigrations())
            {
                await db.Database.ExecuteSqlRawAsync(
                    "INSERT OR IGNORE INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ({0}, {1});",
                    migration,
                    "10.0.0");
            }
        }
        else
        {
            await db.Database.MigrateAsync();
        }
    }

    // The lab's own identity and the template's own name: one-time repairs that change nothing
    // the second time they run, and never overwrite a value the lab typed itself.
    await Miyar.Api.StartupRepairs.ApplyAsync(db);

    if (configuration.GetValue("Database:SeedOnStartup", true))
    {
        var seeded = await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();

        if (seeded.Count > 0)
        {
            // The seed passwords are generated on the spot, never printed and never committed.
            // They are written once beside the database, which is gitignored, so a developer on
            // this machine can sign in while the repository cannot leak a working password.
            var path = configuration["Database:SeedCredentialsPath"]
                       ?? Path.Combine(app.Environment.ContentRootPath, "data", "seed-credentials.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.AppendAllLinesAsync(path, seeded.Select(s => $"{s.Email}\t{s.Password}"));
        }
    }
}

app.Run();

/// <summary>Exposed so the integration tests can boot the real pipeline.</summary>
public partial class Program;
