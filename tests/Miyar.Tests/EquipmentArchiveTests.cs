using Miyar.Application.Devices;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Xunit;

namespace Miyar.Tests;

public class EquipmentArchiveTests
{
    private static EquipmentService Build(TestDb db, FakeCurrentUser user) =>
        new(db.Context, user, TestServices.QrCodeService, new StubFileStorage(), new StubAppLinkBuilder());

    private static FakeCurrentUser Admin() => new() { UserId = 1, Email = "admin@test.local", Role = Domain.Enums.UserRole.Admin };

    private static FakeCurrentUser Tech(int departmentId) => new()
    {
        UserId = 2, Email = "tech@test.local", Role = Domain.Enums.UserRole.User, DepartmentId = departmentId
    };

    [Fact]
    public async Task An_archived_device_leaves_the_register_but_keeps_its_record()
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
            CertificateNumber = "MIYAR-2026-000001",
            InspectedAtUtc = DateTime.UtcNow,
            Passed = true,
            ValidityDays = 365,
            NextDueAtUtc = DateTime.UtcNow.AddDays(365)
        });
        await db.Context.SaveChangesAsync();

        var service = Build(db, Admin());
        await service.ArchiveAsync(device.Id, CancellationToken.None);

        var register = await service.ListAsync(new EquipmentQuery(null, null, null), CancellationToken.None);
        Assert.Equal(0, register.TotalCount);

        var withArchive = await service.ListAsync(new EquipmentQuery(null, null, null, IncludeArchived: true), CancellationToken.None);
        Assert.Equal(1, withArchive.TotalCount);
        Assert.True(withArchive.Items[0].Archived);

        // The device is still readable by id, and its certificate is still there.
        var byId = await service.GetAsync(device.Id, CancellationToken.None);
        Assert.Equal("ELEC-0001", byId.Label);
        Assert.Equal(1, await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .CountAsync(db.Context.Inspections));

        // And it can come back.
        await service.RestoreAsync(device.Id, CancellationToken.None);
        var restored = await service.ListAsync(new EquipmentQuery(null, null, null), CancellationToken.None);
        Assert.Equal(1, restored.TotalCount);
    }

    [Fact]
    public async Task Only_an_administrator_can_archive()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var device = db.AddDevice("ELEC-0001", "SN-1", seed.Electrical.Id, DateTime.UtcNow.AddDays(-10));

        var error = await Assert.ThrowsAsync<ForbiddenException>(
            () => Build(db, Tech(seed.Electrical.Id)).ArchiveAsync(device.Id, CancellationToken.None));

        Assert.Equal(MessageKeys.EquipmentArchiveAdminOnly, error.MessageKey);
    }
}
