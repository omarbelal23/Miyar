using Miyar.Application.Auth;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Xunit;

namespace Miyar.Tests;

public class AuthServiceTests
{
    private static AuthService Build(TestDb db) =>
        new(db.Context, db.PasswordHasher, new StubJwtTokenService());

    [Fact]
    public async Task Login_with_the_email_and_correct_password_returns_a_token_and_the_department()
    {
        using var db = new TestDb();
        db.Seed();

        var result = await Build(db).LoginAsync(new LoginRequest("tech@test.local", "User@12345"), CancellationToken.None);

        Assert.Equal("test-token", result.AccessToken);
        Assert.Equal("User", result.Role);
        Assert.Equal("Electrical Lab", result.DepartmentNameEn);
        Assert.Equal("مستخدم", result.RoleAr);
    }

    [Fact]
    public async Task The_email_is_case_insensitive()
    {
        using var db = new TestDb();
        db.Seed();

        var result = await Build(db).LoginAsync(new LoginRequest("TECH@Test.Local", "User@12345"), CancellationToken.None);

        Assert.Equal("tech@test.local", result.Email);
    }

    [Fact]
    public async Task The_full_name_cannot_sign_in()
    {
        using var db = new TestDb();
        db.Seed();

        // "Tech" is the display name of the seeded user. Only the email is an identity.
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Build(db).LoginAsync(new LoginRequest("Tech", "User@12345"), CancellationToken.None));
    }

    [Fact]
    public async Task Login_with_wrong_password_is_rejected()
    {
        using var db = new TestDb();
        db.Seed();

        var error = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Build(db).LoginAsync(new LoginRequest("tech@test.local", "wrong-password"), CancellationToken.None));

        Assert.Equal(MessageKeys.AuthInvalidCredentials, error.MessageKey);
    }

    [Fact]
    public async Task Unknown_email_gives_the_same_key_as_a_wrong_password()
    {
        using var db = new TestDb();
        db.Seed();

        var error = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Build(db).LoginAsync(new LoginRequest("ghost@test.local", "User@12345"), CancellationToken.None));

        Assert.Equal(MessageKeys.AuthInvalidCredentials, error.MessageKey);
    }

    [Fact]
    public async Task Disabled_account_cannot_log_in()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        seed.Tech.IsActive = false;
        db.Context.SaveChanges();

        var error = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Build(db).LoginAsync(new LoginRequest("tech@test.local", "User@12345"), CancellationToken.None));

        Assert.Equal(MessageKeys.AuthAccountDisabled, error.MessageKey);
    }

    [Fact]
    public async Task Changing_the_password_invalidates_the_old_one()
    {
        using var db = new TestDb();
        var seed = db.Seed();
        var service = Build(db);

        await service.ChangePasswordAsync(seed.Tech.Id, new ChangePasswordRequest("User@12345", "NewPass@2026"), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("tech@test.local", "User@12345"), CancellationToken.None));

        var login = await service.LoginAsync(new LoginRequest("tech@test.local", "NewPass@2026"), CancellationToken.None);
        Assert.Equal("tech@test.local", login.Email);
    }

    [Fact]
    public async Task The_message_table_has_arabic_and_english_for_every_key()
    {
        Assert.Equal("Invalid email or password.", Messages.En(MessageKeys.AuthInvalidCredentials));
        Assert.Equal("البريد الإلكتروني أو كلمة المرور غير صحيحة.", Messages.Ar(MessageKeys.AuthInvalidCredentials));
        Assert.Equal("Equipment with label 'ELEC-1' already exists.", Messages.En(MessageKeys.EquipmentLabelTaken, "ELEC-1"));
        Assert.Equal("فيه جهاز تاني بالليبل «ELEC-1».", Messages.Ar(MessageKeys.EquipmentLabelTaken, "ELEC-1"));
    }
}
