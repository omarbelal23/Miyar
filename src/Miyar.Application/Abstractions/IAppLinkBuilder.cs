namespace Miyar.Application.Abstractions;

/// <summary>
/// Builds the absolute link encoded inside a device QR code, so the URL lives in configuration
/// and not inside the QR printing code.
/// </summary>
public interface IAppLinkBuilder
{
    string BuildEquipmentScanUrl(string qrToken);

    /// <summary>The site's public base URL, used wherever a printed document must point back at us.</summary>
    string PublicBaseUrl { get; }

    /// <summary>The link printed on a certificate: the public verify page, carrying its short code.</summary>
    string BuildCertificateVerifyUrl(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc);

    /// <summary>The short code printed beside that link, so the number alone opens nothing.</summary>
    string CertificateVerifyCode(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc);
}
