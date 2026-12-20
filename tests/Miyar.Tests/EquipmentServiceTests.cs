using Microsoft.EntityFrameworkCore;
using Miyar.Application.Devices;
using Miyar.Application.Localization;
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

    [Fact]
    public async Task A_device_that_has_been_inspected_cannot_be_deleted()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        db.Context.Inspections.Add(new Domain.Entities.Inspection
        {
            EquipmentId = device.Id,
            DepartmentId = seed.Electrical.Id,
            InspectorUserId = seed.Admin.Id,
            InspectorName = "م. أحمد",
            CertificateNumber = "ن/202/52-0001",
            InspectedAtUtc = DateTime.UtcNow,
            Passed = true,
            ValidityDays = 365,
            NextDueAtUtc = DateTime.UtcNow.AddDays(365)
        });
        await db.Context.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => Build(db, Admin()).DeleteAsync(device.Id, CancellationToken.None));

        Assert.Equal(MessageKeys.EquipmentDeleteHasRecords, error.MessageKey);
        Assert.NotNull(await db.Context.Equipment.FindAsync(device.Id));
        Assert.Equal(1, await db.Context.Inspections.CountAsync());
    }

    [Fact]
    public async Task A_device_with_no_records_can_still_be_deleted()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0009", "SN-9", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));

        await Build(db, Admin()).DeleteAsync(device.Id, CancellationToken.None);

        Assert.Null(await db.Context.Equipment.FindAsync(device.Id));
    }

    [Fact]
    public async Task A_stale_edit_is_refused_instead_of_overwriting()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        var service = Build(db, Admin());
        var current = await service.GetAsync(device.Id, CancellationToken.None);

        var edit = new UpdateEquipmentRequest(
            "ELEC-0001", "PN-1", "SN-1", "0-10", "0.1", 365, current.LastCalibratedAtUtc, current.Version);

        await service.UpdateAsync(device.Id, edit, CancellationToken.None);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => service.UpdateAsync(device.Id, edit, CancellationToken.None));

        Assert.Equal(MessageKeys.EquipmentModifiedBySomeoneElse, error.MessageKey);
    }

    [Fact]
    public async Task A_change_and_its_audit_row_land_together()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        var before = await db.Context.AuditEntries.CountAsync();

        var service = Build(db, Admin());
        var current = await service.GetAsync(device.Id, CancellationToken.None);
        await service.UpdateAsync(
            device.Id,
            new UpdateEquipmentRequest("ELEC-0001", "PN-2", "SN-1", "0-10", "0.1", 365, current.LastCalibratedAtUtc, current.Version),
            CancellationToken.None);

        Assert.Equal(before + 1, await db.Context.AuditEntries.CountAsync());
    }

    [Fact]
    public async Task A_rejected_save_leaves_no_audit_row()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));
        var before = await db.Context.AuditEntries.CountAsync();

        var service = Build(db, Admin());

        // The label is already taken, so the save is refused.
        await Assert.ThrowsAnyAsync<Exception>(() => service.CreateAsync(
            new CreateEquipmentRequest("ELEC-0001", "PN-9", "SN-9", "0-10", "0.1", seed.Electrical.Id, 365, null),
            CancellationToken.None));

        Assert.Equal(before, await db.Context.AuditEntries.CountAsync());
    }
}
