using Miyar.Domain.Common;

namespace Miyar.Domain.Entities;

/// <summary>
/// One signature block a form carries, as the form prints it: the role over the line and the
/// position under it. The accredited form has three (Lab Technician, Lab Section Head, Lab
/// Technical Manager); the unaccredited one has two. The names are never here - they belong to the
/// job that was signed.
/// </summary>
public class CertificateTemplateSignature : BaseEntity
{
    public int CertificateTemplateId { get; set; }

    public CertificateTemplate? CertificateTemplate { get; set; }

    public int Slot { get; set; }

    /// <summary>The role as the form prints it, e.g. "Calibrated by".</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>The position under the name, e.g. "Lab Technician".</summary>
    public string? Position { get; set; }

    /// <summary>Some forms mark one signature with an asterisk; this keeps that as the form has it.</summary>
    public bool IsRequired { get; set; } = true;
}
