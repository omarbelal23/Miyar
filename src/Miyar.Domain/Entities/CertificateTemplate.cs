using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// One printable certificate form, described as data rather than as code.
///
/// The lab has more than one: F/AD.P/11/03 is the EGAC-accredited sheet with two runs per point,
/// a drift block, an uncertainty budget and three signatures; F/AD.P/11/01 is the unaccredited
/// sheet with one reading per point and two signatures. The differences are not cosmetic - they
/// change what the wizard must collect and what the server must refuse to issue without - so they
/// are switches on this row, and adding the next form the lab sends is a row, not a rewrite.
/// </summary>
public class CertificateTemplate : BaseEntity
{
    /// <summary>The form number printed at the foot, e.g. F/AD.P/11/03.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>EGAC, ISO 17025, or whatever the form states. Empty when the form claims none.</summary>
    public string? AccreditationBody { get; set; }

    /// <summary>The accreditation certificate number, e.g. 040513/1. Null on an unaccredited form.</summary>
    public string? AccreditationNumber { get; set; }

    /// <summary>The paragraph the form prints at its foot, verbatim from the form.</summary>
    public string? FooterText { get; set; }

    /// <summary>The procedure number this form names by default, e.g. Tech.P/17.</summary>
    public string? DefaultProcedure { get; set; }

    /// <summary>How many signature slots the form carries, with their roles.</summary>
    public int SignatureSlots { get; set; } = 2;

    /// <summary>Two runs per point (M1 and M2), which is what makes hysteresis computable.</summary>
    public bool RequiresTwoRuns { get; set; }

    /// <summary>A drift block against the device's previous certificate.</summary>
    public bool RequiresDrift { get; set; }

    /// <summary>The ten-component uncertainty budget with its divisors and K.</summary>
    public bool RequiresUncertaintyBudget { get; set; }

    /// <summary>Temperature at the start and at the end, with the average and the delta.</summary>
    public bool RequiresEnvironmentPair { get; set; }

    /// <summary>
    /// How the tolerance line is worded: "Accuracy Class % x FS" on both forms we have, so the
    /// tolerance is the accuracy class times full scale, and the paper prints both the class and
    /// the figure it produced.
    /// </summary>
    public string ToleranceBasis { get; set; } = "accuracy_class_fs";

    public bool IsActive { get; set; } = true;
}
