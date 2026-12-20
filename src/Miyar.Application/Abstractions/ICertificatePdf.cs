using Miyar.Application.Inspections;

namespace Miyar.Application.Abstractions;

/// <summary>
/// Renders a certificate. The application layer decides what a certificate says; the
/// infrastructure layer decides what a page looks like.
/// </summary>
public interface ICertificatePdf
{
    byte[] Render(InspectionCertificateDto certificate);
}
