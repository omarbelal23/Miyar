using Miyar.Application.Devices;
using Miyar.Domain.Common;
using Xunit;

namespace Miyar.Tests;

public class EquipmentServiceTests
{
    private static EquipmentService Build(TestDb db, FakeCurrentUser user) =>
        new(db.Context, user, TestServices.QrCodeService, new StubFileStorage(), new StubAppLinkBuilder());

    private static FakeCurrentUser Admin() => new() { UserId = 1, Email = "admin@test.local", Role = Domain.Enums.UserRole.Admin };

    private static FakeCurrentUser Tech(int departmentId) => new()
    {
        UserId = 2,
        Email = "tech@test.local",
        Role = Domain.Enums.UserRole.User,
        DepartmentId = departmentId
    };

    [Fact]
    public async Task A_technician_sees_only_their_own_departments_equipment()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        db.AddDevice("PRES-0001", "SN-2", seed.Pressure.Id, DateTime.UtcNow.AddDays(-10));

        var result = await Build(db, Tech(seed.Electrical.Id))
            .ListAsync(new EquipmentQuery(null, null, null), CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("ELEC-0001", result.Items[0].Label);
    }

    [Fact]
    public async Task An_admin_sees_every_department()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        db.AddDevice("PRES-0001", "SN-2", seed.Pressure.Id, DateTime.UtcNow.AddDays(-10));

        var result = await Build(db, Admin()).ListAsync(new EquipmentQuery(null, null, null), CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task Reading_another_departments_device_returns_not_found()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var foreign = db.AddDevice("PRES-0001", "SN-2", seed.Pressure.Id, DateTime.UtcNow.AddDays(-10));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Build(db, Tech(seed.Electrical.Id)).GetAsync(foreign.Id, CancellationToken.None));
    }

    [Fact]
    public async Task A_technician_cannot_file_a_device_into_another_department()
    {
        using var db = new TestDb();
        var seed = db.Seed();

        var request = new CreateEquipmentRequest(
            "ELEC-9999", "PART", "SN-9", "0-10", "+/-1%", seed.Pressure.Id, 365, null);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Build(db, Tech(seed.Electrical.Id)).CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task A_new_device_gets_an_opaque_qr_token_and_a_due_date()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var calibratedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        var request = new CreateEquipmentRequest(
            "ELEC-0101", "PART", "SN-101", "0-600 V", "+/-0.5%", seed.Electrical.Id, 365, calibratedAt);

        var created = await Build(db, Tech(seed.Electrical.Id)).CreateAsync(request, CancellationToken.None);

        Assert.Equal(32, created.QrToken.Length);
        Assert.NotEqual("0", created.QrToken);
        Assert.Equal(calibratedAt.AddDays(365), created.NextDueAtUtc);
        Assert.Equal("InService", created.State);
    }

    [Fact]
    public async Task A_duplicate_label_is_rejected()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow);

        var request = new CreateEquipmentRequest(
            "elec-0001", "PART", "SN-2", "0-10", "+/-1%", seed.Electrical.Id, 365, null);

        await Assert.ThrowsAsync<ConflictException>(() =>
            Build(db, Admin()).CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task A_qr_token_from_another_department_cannot_be_scanned()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var foreign = db.AddDevice("PRES-0001", "SN-2", seed.Pressure.Id, DateTime.UtcNow);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Build(db, Tech(seed.Electrical.Id)).GetByQrTokenAsync(foreign.QrToken, CancellationToken.None));
    }

    [Fact]
    public async Task Filtering_by_state_splits_overdue_and_out_of_service()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-400));
        db.AddDevice("ELEC-0002", "SN-2", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10), outOfService: true);

        var service = Build(db, Admin());
        var overdue = await service.ListAsync(new EquipmentQuery(null, null, "Overdue"), CancellationToken.None);
        var outOfService = await service.ListAsync(new EquipmentQuery(null, null, "OutOfService"), CancellationToken.None);

        Assert.Single(overdue.Items);
        Assert.Equal("ELEC-0001", overdue.Items[0].Label);
        Assert.Single(outOfService.Items);
        Assert.Equal("ELEC-0002", outOfService.Items[0].Label);
    }
}
