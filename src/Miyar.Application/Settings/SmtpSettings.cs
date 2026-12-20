using System.Net.Mail;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Application.Settings;

/// <summary>The SMTP configuration as it is used, with the real password. Never sent to a client.</summary>
public record SmtpConfig(
    string Host,
    int Port,
    string Security,
    string? UserName,
    string Password,
    string FromAddress,
    string FromName,
    bool Enabled,
    DateTime? UpdatedAtUtc = null)
{
    public static readonly SmtpConfig Empty = new(string.Empty, 587, "StartTls", null, string.Empty, string.Empty, "Miyar", false);
}

/// <summary>What the settings screen receives: the password is replaced by a yes/no flag.</summary>
public record SmtpSettingsDto(
    string Host,
    int Port,
    string Security,
    string? UserName,
    bool HasPassword,
    string FromAddress,
    string FromName,
    bool Enabled,
    DateTime? UpdatedAtUtc);

/// <summary>A blank or missing password keeps the saved one, so the screen never has to resend it.</summary>
public record UpdateSmtpSettingsRequest(
    string Host,
    int Port,
    string Security,
    string? UserName,
    string? Password,
    string FromAddress,
    string FromName,
    bool Enabled);

public record SendTestEmailRequest(string? To);

/// <summary>Where the SMTP settings live. Implemented over the AppSettings table.</summary>
public interface ISmtpSettingsStore
{
    Task<SmtpConfig> GetAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(SmtpConfig config, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads and writes the mail settings, and proves them by sending a real message.
/// Only an administrator can reach it; the controller enforces that.
/// </summary>
public class SmtpSettingsService
{
    private static readonly string[] AllowedSecurity = ["None", "StartTls", "Ssl"];

    private readonly ISmtpSettingsStore _store;
    private readonly IEmailSender _emailSender;
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public SmtpSettingsService(
        ISmtpSettingsStore store,
        IEmailSender emailSender,
        IApplicationDbContext db,
        ICurrentUser currentUser)
    {
        _store = store;
        _emailSender = emailSender;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<SmtpSettingsDto> GetAsync(CancellationToken cancellationToken = default) =>
        ToDto(await _store.GetAsync(cancellationToken));

    public async Task<SmtpSettingsDto> UpdateAsync(UpdateSmtpSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var host = (request.Host ?? string.Empty).Trim();
        var fromAddress = (request.FromAddress ?? string.Empty).Trim();
        var security = string.IsNullOrWhiteSpace(request.Security) ? "StartTls" : request.Security.Trim();

        if (request.Port is < 1 or > 65535)
        {
            throw new InvalidOperationException("smtp.invalidPort");
        }

        if (!AllowedSecurity.Contains(security))
        {
            throw new InvalidOperationException("smtp.invalidSecurity");
        }

        if (request.Enabled && host.Length == 0)
        {
            throw new InvalidOperationException("smtp.hostRequired");
        }

        if (request.Enabled && !IsEmail(fromAddress))
        {
            throw new InvalidOperationException("smtp.invalidFromAddress");
        }

        var existing = await _store.GetAsync(cancellationToken);
        var passwordKept = string.IsNullOrWhiteSpace(request.Password);
        var password = passwordKept ? existing.Password : request.Password!.Trim();

        var config = new SmtpConfig(
            host,
            request.Port,
            security,
            string.IsNullOrWhiteSpace(request.UserName) ? null : request.UserName.Trim(),
            password,
            fromAddress,
            string.IsNullOrWhiteSpace(request.FromName) ? "Miyar" : request.FromName.Trim(),
            request.Enabled);

        await _store.SaveAsync(config, cancellationToken);

        // An explicit audit line: the settings table is not audited automatically because it holds
        // a credential, and this summary names only what changed, never the password itself.
        _db.AuditEntries.Add(new AuditEntry
        {
            AtUtc = DateTime.UtcNow,
            UserId = _currentUser.UserId,
            UserEmail = _currentUser.Email,
            Entity = "SmtpSettings",
            Action = "Modified",
            Summary = $"host={config.Host}:{config.Port}; security={config.Security}; from={config.FromAddress}; password={(passwordKept ? "unchanged" : "changed")}; enabled={config.Enabled}"
        });

        await _db.SaveChangesAsync(cancellationToken);

        return ToDto(config with { UpdatedAtUtc = DateTime.UtcNow });
    }

    /// <summary>Sends a real message with the saved settings, so a wrong password shows up here.</summary>
    public async Task<string> SendTestAsync(string? to, CancellationToken cancellationToken = default)
    {
        var config = await _store.GetAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(config.Host))
        {
            throw new InvalidOperationException("smtp.notConfigured");
        }

        var recipient = string.IsNullOrWhiteSpace(to) ? config.FromAddress : to.Trim();

        if (!IsEmail(recipient))
        {
            throw new InvalidOperationException("smtp.invalidRecipient");
        }

        var body = $"""
            <div style="font-family:Segoe UI,Tahoma,Arial,sans-serif;direction:rtl;text-align:right">
              <h2 style="margin:0 0 8px">رسالة تجريبية من معيار</h2>
              <p style="margin:0 0 12px;color:#475569">إذا وصلتك هذه الرسالة، فإعدادات البريد تعمل وستصل تنبيهات المعايرة إلى هذا العنوان.</p>
              <p style="margin:0;color:#94a3b8;font-size:12px;direction:ltr;text-align:left">Miyar calibration · SMTP test message · {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC</p>
            </div>
            """;

        await _emailSender.SendAsync(
            new EmailMessage(recipient, "معيار · رسالة تجريبية / Miyar SMTP test", body, $"Miyar SMTP test sent {DateTime.UtcNow:u}"),
            cancellationToken);

        return recipient;
    }

    private static SmtpSettingsDto ToDto(SmtpConfig c) => new(
        c.Host,
        c.Port,
        c.Security,
        c.UserName,
        !string.IsNullOrEmpty(c.Password),
        c.FromAddress,
        c.FromName,
        c.Enabled,
        c.UpdatedAtUtc);

    private static bool IsEmail(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(value);
            return address.Address == value;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
