using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// The acceptance limit for a kind of device, set once per type.
///
/// The government register names a type on every device in its own words ("عداد ضغط مركز"), so the
/// type is that name rather than a new thing somebody must assign: 444 devices, 8 types, 8 figures.
/// The figure is the percentage of full scale the register's "% FS" column never carries.
/// </summary>
public class DeviceTypeSetting : BaseEntity
{
    /// <summary>The type name as the register writes it, trimmed and case-folded.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The same name as the register printed it, for showing on screen.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// The type in English, which is what the certificate prints. The register is written in
    /// Arabic and the certificate's fields are English, so this is the one place the two meet.
    /// Empty until the lab supplies it, and the sheet then says the field is to be completed
    /// rather than carrying an Arabic run an English reader cannot shape.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// Acceptance as a percentage of full scale. Null means nobody has decided it, and a
    /// certificate for a device of this type records no decision rather than inventing a limit.
    /// </summary>
    public decimal? AcceptancePercentFs { get; set; }
}
