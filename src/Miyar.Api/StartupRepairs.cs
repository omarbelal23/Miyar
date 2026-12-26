using Microsoft.EntityFrameworkCore;
using Miyar.Application.Localization;
using Miyar.Application.Settings;
using Miyar.Infrastructure.Persistence;

namespace Miyar.Api;

/// <summary>
/// Two repairs that run on every start and change nothing the second time.
///
/// The lab's identity belongs on its certificates: on the paper the laboratory block is
/// pre-printed on the form, so it is the lab's fixed identity, not something typed per
/// certificate. This instance serves one laboratory, and it was printing the block empty.
/// Only keys that are absent or blank are written; a value already in the database wins, so
/// anything the lab typed itself is never overwritten.
///
/// The non-accredited template was named "شهادة معايرة غير معتمدة (ISO 17025)". The ISO suffix is
/// ours, not the lab's: its own sheet is titled "Certificate of Calibration" with no standard
/// number and no accreditation body on page one. The name is the only place the string reached a
/// person, and it is renamed here rather than edited by hand so every instance agrees.
/// </summary>
public static class StartupRepairs
{
    private static readonly (string Key, string Value)[] LabDefaults =
    {
        (LabProfileService.NameEnKey, "Aircraft factory, calibration laboratory"),
        (LabProfileService.AddressEnKey, "Helwan el hammam at - Cairo Egypt"),
        (LabProfileService.TelephonesKey, "25480152 25554543"),
        (LabProfileService.FaxesKey, "25556330 25583603")
    };

    private const string OldTemplateName = "شهادة معايرة غير معتمدة (ISO 17025)";
    private const string NewTemplateName = "شهادة معايرة غير معتمدة";

    public static async Task ApplyAsync(MiyarDbContext db, CancellationToken cancellationToken = default)
    {
        var existing = await db.AppSettings
            .Where(s => LabDefaults.Select(d => d.Key).Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        foreach (var (key, value) in LabDefaults)
        {
            var current = existing.TryGetValue(key, out var stored) ? stored : null;

            if (!string.IsNullOrWhiteSpace(current))
            {
                continue;
            }

            if (current is null)
            {
                db.AppSettings.Add(new Miyar.Domain.Entities.AppSetting { Key = key, Value = value, UpdatedAtUtc = DateTime.UtcNow });
            }
            else
            {
                var row = await db.AppSettings.FirstAsync(s => s.Key == key, cancellationToken);
                row.Value = value;
                row.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        var template = await db.CertificateTemplates.FirstOrDefaultAsync(t => t.Name == OldTemplateName, cancellationToken);
        if (template is not null)
        {
            template.Name = NewTemplateName;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
