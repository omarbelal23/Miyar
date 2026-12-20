namespace Miyar.Domain.Entities;

/// <summary>
/// One configuration value the administrator can change at runtime, such as the SMTP host.
/// It deliberately does not inherit BaseEntity: settings hold credentials, so they are kept out
/// of the automatic audit trail. The settings service writes its own audit line, and that line
/// never contains a password.
/// </summary>
public class AppSetting
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
