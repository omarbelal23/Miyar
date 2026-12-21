using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;
using Miyar.Infrastructure.Qr;

namespace Miyar.Tests;

/// <summary>A current user that the test sets by hand, standing in for the JWT claims.</summary>
public class FakeCurrentUser : ICurrentUser
{
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public UserRole? Role { get; set; }
    public int? DepartmentId { get; set; }
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsAuthenticated => UserId is not null;
}

public class StubJwtTokenService : IJwtTokenService
{
    public JwtToken Create(User user) => new("test-token", DateTime.UtcNow.AddHours(1));
}

public class StubFileStorage : IFileStorage
{
    public Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken) =>
        Task.FromResult("/uploads/equipment/test.png");

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class StubAppLinkBuilder : IAppLinkBuilder
{
    public string PublicBaseUrl => "https://miyar.test";

    public string BuildEquipmentScanUrl(string qrToken) => $"https://miyar.test/equipment/{qrToken}";
}

public static class TestServices
{
    public static IQrCodeService QrCodeService => new QrCodeService();
}
