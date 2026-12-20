using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Settings;
using Miyar.Domain.Entities;

namespace Miyar.Infrastructure.Email;

/// <summary>
/// Keeps the mail settings in the AppSettings table. The password is encrypted on the way in and
/// decrypted on the way out, so the database file alone does not reveal the mailbox password.
/// </summary>
public class SmtpSettingsStore : ISmtpSettingsStore
{
    private const string HostKey = "smtp.host";
    private const string PortKey = "smtp.port";
    private const string SecurityKey = "smtp.security";
    private const string UserNameKey = "smtp.username";
    private const string PasswordKey = "smtp.password";
    private const string FromAddressKey = "smtp.fromAddress";
    private const string FromNameKey = "smtp.fromName";
    private const string EnabledKey = "smtp.enabled";

    private readonly IApplicationDbContext _db;
    private readonly ISecretProtector _protector;

    public SmtpSettingsStore(IApplicationDbContext db, ISecretProtector protector)
    {
        _db = db;
        _protector = protector;
    }

    public async Task<SmtpConfig> GetAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.AppSettings
            .Where(s => s.Key.StartsWith("smtp."))
            .ToListAsync(cancellationToken);

        var map = rows.ToDictionary(r => r.Key, r => r.Value);

        var port = 587;
        if (map.TryGetValue(PortKey, out var portText) && int.TryParse(portText, out var parsedPort))
        {
            port = parsedPort;
        }

        var updated = rows.Count == 0 ? (DateTime?)null : rows.Max(r => r.UpdatedAtUtc);

        return new SmtpConfig(
            map.GetValueOrDefault(HostKey, string.Empty),
            port,
            map.GetValueOrDefault(SecurityKey, "StartTls"),
            map.GetValueOrDefault(UserNameKey),
            _protector.Unprotect(map.GetValueOrDefault(PasswordKey, string.Empty)),
            map.GetValueOrDefault(FromAddressKey, string.Empty),
            map.GetValueOrDefault(FromNameKey, "Miyar"),
            map.TryGetValue(EnabledKey, out var enabledText) && bool.TryParse(enabledText, out var enabled) && enabled,
            updated);
    }

    public async Task SaveAsync(SmtpConfig config, CancellationToken cancellationToken = default)
    {
        var existing = await _db.AppSettings
            .Where(s => s.Key.StartsWith("smtp."))
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(s => s.Key);

        Upsert(HostKey, config.Host);
        Upsert(PortKey, config.Port.ToString());
        Upsert(SecurityKey, config.Security);
        Upsert(UserNameKey, config.UserName ?? string.Empty);
        Upsert(PasswordKey, _protector.Protect(config.Password ?? string.Empty));
        Upsert(FromAddressKey, config.FromAddress);
        Upsert(FromNameKey, config.FromName);
        Upsert(EnabledKey, config.Enabled.ToString());

        await _db.SaveChangesAsync(cancellationToken);

        void Upsert(string key, string value)
        {
            if (byKey.TryGetValue(key, out var row))
            {
                if (row.Value != value)
                {
                    row.Value = value;
                    row.UpdatedAtUtc = DateTime.UtcNow;
                }

                return;
            }

            _db.AppSettings.Add(new AppSetting { Key = key, Value = value, UpdatedAtUtc = DateTime.UtcNow });
        }
    }
}
