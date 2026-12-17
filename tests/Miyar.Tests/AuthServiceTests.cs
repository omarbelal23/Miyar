using Miyar.Application.Auth;
using Miyar.Domain.Common;
using Xunit;

namespace Miyar.Tests;

public class AuthServiceTests
{
    private static AuthService Build(TestDb db) =>
        new(db.Context, db.PasswordHasher, new StubJwtTokenService());

    [Fact]
    public async Task Login_with_correct_password_returns_token_and_department()
    {
        using var db = new TestDb();
        db.Seed();

        var result = await Build(db).LoginAsync(new LoginRequest("tech", "User@12345"), CancellationToken.None);

        Assert.Equal("test-token", result.AccessToken);
        Assert.Equal("User", result.Role);
        Assert.Equal("Electrical Lab", result.DepartmentNameEn);
    }

    [Fact]
    public async Task Login_is_case_insensitive_on_the_username()
    {
        using var db = new TestDb();
        db.Seed();

        var result = await Build(db).LoginAsync(new LoginRequest("TECH", "User@12345"), CancellationToken.None);

        Assert.Equal("tech", result.UserName);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_rejected()
    {
        using var db = new TestDb();
        db.Seed();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Build(db).LoginAsync(new LoginRequest("tech", "wrong-password"), CancellationToken.None));
    }

    [Fact]
    public async Task Unknown_username_gives_the_same_error_as_a_wrong_password()
    {
        using var db = new TestDb();
        db.Seed();

        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Build(db).LoginAsync(new LoginRequest("ghost", "User@12345"), CancellationToken.None));

        Assert.Equal("Invalid username or password.", unknown.Message);
    }

    [Fact]
    public async Task Disabled_account_cannot_log_in()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        seed.Tech.IsActive = false;
        db.Context.SaveChanges();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Build(db).LoginAsync(new LoginRequest("tech", "User@12345"), CancellationToken.None));
    }

    [Fact]
    public async Task Changing_the_password_invalidates_the_old_one()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var service = Build(db);

        await service.ChangePasswordAsync(seed.Tech.Id, new ChangePasswordRequest("User@12345", "NewPass@2026"), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("tech", "User@12345"), CancellationToken.None));

        var login = await service.LoginAsync(new LoginRequest("tech", "NewPass@2026"), CancellationToken.None);
        Assert.Equal("tech", login.UserName);
    }
}
