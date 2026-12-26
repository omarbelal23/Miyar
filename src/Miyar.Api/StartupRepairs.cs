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

    // The accredited sheet's footer, word for word from the lab's own workbook (cells 211-214 of
    // F/AD.P/11/03): "This certificate is issued in accordance with the requirements of Egyptian
    // Accreditation Council ( EGAC) ...". The seeded paragraph was ours, with British spellings and
    // a clause his sheet does not have. His workbook wins on his paper.
    private const string OurAccreditedFooter =
        "This certificate is issued in accordance with the requirements of the Egyptian Accreditation Council (EGAC). " +
        "It provides traceability of measurement to recognised national standards and to units of measurement realised at " +
        "the national laboratories. This certificate may not be reproduced other than in full, except with the prior " +
        "written approval of the issuing laboratory.";

    private const string OurUnaccreditedFooter =
        "This certificate is issued in accordance with the requirements of ISO 17025. It provides traceability of measurement " +
        "to recognised national standards and to units of measurement realised at the national laboratories. This certificate " +
        "may not be reproduced other than in full, except with the prior written approval of the issuing laboratory.";

    // Cells 75-78 of his own F/AD.P/11/01. His sentence reads as it reads on his sheet; it is his
    // controlled document and the system prints his words, not a tidied version of them.
    private const string HisUnaccreditedFooter =
        "This certificate is issued in accordance with the requirements of ISO 17025. It provides traceability of measurement " +
        "recognized national standards laboratories. This certificate may not be reproduced other in full, except with the prior " +
        "written approval of the issuing laboratory";

    private const string HisAccreditedFooter =
        "This certificate is issued in accordance with the requirements of Egyptian Accreditation Council ( EGAC) " +
        "It provides traceability of measurement to recognized national standards,Physical Laboratory or other " +
        "recognized national standards and to units of measurement realized at the National laboratories " +
        "This certificate may not be reproduced other in full, except with the prior written approval of the issuing laboratory";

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

        // The footer is replaced only where it is still exactly the paragraph we seeded: a footer the
        // lab has edited itself is its own text and stays.
        var accredited = await db.CertificateTemplates.FirstOrDefaultAsync(t => t.Code == "F/AD.P/11/03", cancellationToken);
        if (accredited is not null && string.Equals(accredited.FooterText, OurAccreditedFooter, StringComparison.Ordinal))
        {
            accredited.FooterText = HisAccreditedFooter;
        }

        var unaccredited = await db.CertificateTemplates.FirstOrDefaultAsync(t => t.Code == "F/AD.P/11/01", cancellationToken);
        if (unaccredited is not null && string.Equals(unaccredited.FooterText, OurUnaccreditedFooter, StringComparison.Ordinal))
        {
            unaccredited.FooterText = HisUnaccreditedFooter;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
