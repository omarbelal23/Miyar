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
        var service = new InspectionService(db.Context, Admin());
        var year = DateTime.UtcNow.Year;

        for (var i = 1; i <= 3; i++)
        {
            var created = await service.CreateAsync(
                new CreateInspectionRequest(device.Id, DateTime.UtcNow, true, 365, null),
                CancellationToken.None);

            Assert.Equal($"MIYAR-{year}-{i:D6}", created.CertificateNumber);
        }
    }
}
