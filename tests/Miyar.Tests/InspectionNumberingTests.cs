using Miyar.Application.Inspections;
using Xunit;

namespace Miyar.Tests;

public class InspectionNumberingTests
{
    private static FakeCurrentUser Admin() => new()
    {
        UserId = 1,
        Email = "admin@test.local",
        Role = Domain.Enums.UserRole.Admin
    };

    [Fact]
    public async Task Certificate_numbers_are_sequential_per_year()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        var service = new InspectionService(db.Context, Admin(), new StubAppLinkBuilder());
        var year = DateTime.UtcNow.Year;

        for (var i = 1; i <= 3; i++)
        {
            // A job with no readings is refused now (inspection.needs_readings), so the numbering
            // test records the one point a job needs before it can be issued.
            var created = await service.CreateAsync(
                new CreateInspectionRequest(
                    device.Id, DateTime.UtcNow, true, 365, null,
                    Readings: new[] { new CreateReadingRequest("0", 0m, 0m, 1m, "bar") },
                    // The form is a required choice now: a job without one is refused.
                    CertificateTemplateCode: "N/523/4-A"),
                CancellationToken.None);

            Assert.Equal($"MIYAR-{year}-{i:D6}", created.CertificateNumber);
        }
    }
}
