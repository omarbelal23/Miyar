using Miyar.Application.Abstractions;
using Miyar.Application.Inspections;

namespace Miyar.Api.Services;

/// <summary>
/// Works out the address the outside world uses for this deployment.
///
/// The configured App:PublicBaseUrl is honoured when it is a real address. When it is missing or
/// still the development default ("localhost"), the address is taken from the request itself, so
/// a printed certificate can never point at the developer's machine. That happened once: the
/// live site was serving certificates whose verify link read http://localhost:5080.
/// </summary>
public class PublicAddressLinkBuilder : IAppLinkBuilder
{
    private const string DevelopmentDefault = "http://localhost:5080";

    private readonly string _configured;
    private readonly IReadOnlyList<string> _verifySecrets;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PublicAddressLinkBuilder(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _configured = (configuration["App:PublicBaseUrl"] ?? string.Empty).Trim().TrimEnd('/');
        _verifySecrets = VerifyCode.SecretsFrom(
            configuration["App:VerifyCodeSecret"],
            configuration["App:VerifyCodeSecretPrevious"],
            configuration["Jwt:Key"]);
        _httpContextAccessor = httpContextAccessor;
    }

    public string PublicBaseUrl
    {
        get
        {
            if (IsUsable(_configured))
            {
                return _configured;
            }

            var request = _httpContextAccessor.HttpContext?.Request;

            if (request is null || !request.Host.HasValue)
            {
                return _configured.Length > 0 ? _configured : DevelopmentDefault;
            }

            return $"{request.Scheme}://{request.Host.Value}";
        }
    }

    public string BuildEquipmentScanUrl(string qrToken) => $"{PublicBaseUrl}/equipment/{qrToken}";

    public string BuildCertificateVerifyUrl(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc) =>
        $"{PublicBaseUrl}/verify/{certificateNumber}?k={CertificateVerifyCode(certificateNumber, serialNumber, inspectedAtUtc)}";

    public string CertificateVerifyCode(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc) =>
        VerifyCode.For(certificateNumber, serialNumber, inspectedAtUtc, _verifySecrets[0]);

    private static bool IsUsable(string value) =>
        value.Length > 0
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && !uri.IsLoopback
        && !uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase);
}
