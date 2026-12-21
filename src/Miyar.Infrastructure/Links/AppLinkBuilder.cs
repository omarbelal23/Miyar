using Microsoft.Extensions.Configuration;
using Miyar.Application.Abstractions;
using Miyar.Application.Inspections;

namespace Miyar.Infrastructure.Links;

/// <summary>
/// Builds the URL written inside the QR code, from configuration, so the same build works
/// on localhost and on the deployed site.
/// </summary>
public class AppLinkBuilder : IAppLinkBuilder
{
    private readonly string _publicBaseUrl;
    private readonly IReadOnlyList<string> _verifySecrets;

    public AppLinkBuilder(IConfiguration configuration)
    {
        _publicBaseUrl = (configuration["App:PublicBaseUrl"] ?? "http://localhost:5080").TrimEnd('/');
        _verifySecrets = VerifyCode.SecretsFrom(
            configuration["App:VerifyCodeSecret"],
            configuration["App:VerifyCodeSecretPrevious"],
            configuration["Jwt:Key"]);
    }

    public string PublicBaseUrl => _publicBaseUrl;

    public string BuildEquipmentScanUrl(string qrToken) =>
        $"{_publicBaseUrl}/equipment/{qrToken}";

    public string BuildCertificateVerifyUrl(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc) =>
        $"{_publicBaseUrl}/verify/{certificateNumber}?k={CertificateVerifyCode(certificateNumber, serialNumber, inspectedAtUtc)}";

    public string CertificateVerifyCode(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc) =>
        VerifyCode.For(certificateNumber, serialNumber, inspectedAtUtc, _verifySecrets[0]);
}
