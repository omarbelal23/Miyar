using Miyar.Application.Localization;
using Miyar.Application.Users;
using Miyar.Domain.Common;
using Xunit;

namespace Miyar.Tests;

public class UserProfileTests
{
    private static FakeCurrentUser Admin() => new() { UserId = 1, Username = "admin", Role = Domain.Enums.UserRole.Admin };

    private static UserService Build(TestDb db, FakeCurrentUser user) =>
        new(db.Context, user, db.PasswordHasher);

    [Fact]
    public async Task A_users_profile_answers_whether_they_have_complaints()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var service = Build(db, Admin());

        var created = await service.CreateAsync(
            new CreateUserRequest("محمود ابراهيم", "mahmoud", "Passw0rd!2026", "User", seed.Pressure.Id,
                "الجيزة، شارع الهرم", 2019),
            CancellationToken.None);

        var clean = await service.GetProfileAsync(created.Id, CancellationToken.None);
        Assert.False(clean.User.HasComplaints);
        Assert.Equal(0, clean.User.ComplaintCount);
        Assert.Equal(2019, clean.User.HireYear);
        Assert.Equal("الجيزة، شارع الهرم", clean.User.Address);

        await service.AddComplaintAsync(created.Id, new CreateComplaintRequest("تأخر تسليم تقرير", "تأخر التقرير أسبوعين عن الموعد."), CancellationToken.None);
        await service.AddComplaintAsync(created.Id, new CreateComplaintRequest("سوء تعامل", "شكوى من مندوب أحد المعامل."), CancellationToken.None);

        var withComplaints = await service.GetProfileAsync(created.Id, CancellationToken.None);
        Assert.True(withComplaints.User.HasComplaints);
        Assert.Equal(2, withComplaints.User.ComplaintCount);
        Assert.Equal(2, withComplaints.User.OpenComplaintCount);
        Assert.Equal(2, withComplaints.Complaints.Count);

        var first = withComplaints.Complaints[0];
        await service.ResolveComplaintAsync(created.Id, first.Id, new ResolveComplaintRequest("تمت المناقشة وأُغلق الموضوع."), CancellationToken.None);

        var after = await service.GetProfileAsync(created.Id, CancellationToken.None);
        Assert.Equal(1, after.User.OpenComplaintCount);
        Assert.Equal(2, after.User.ComplaintCount);
        Assert.Contains(after.Complaints, c => c.IsResolved && c.Resolution != null);
    }

    [Fact]
    public async Task A_username_must_be_unique_and_a_complaint_needs_details()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var service = Build(db, Admin());

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(
            new CreateUserRequest("مكرر", "tech", "Passw0rd!2026", "User", seed.Electrical.Id), CancellationToken.None));

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(
            new CreateUserRequest("بلا اسم دخول", "x", "Passw0rd!2026", "User", seed.Electrical.Id), CancellationToken.None));

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.AddComplaintAsync(seed.Tech.Id, new CreateComplaintRequest("عنوان", "  "), CancellationToken.None));
    }
}
