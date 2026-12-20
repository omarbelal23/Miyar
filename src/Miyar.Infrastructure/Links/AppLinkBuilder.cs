using Microsoft.Extensions.Configuration;
using Miyar.Application.Abstractions;

namespace Miyar.Infrastructure.Links;

/// <summary>
/// Builds the URL written inside the QR code, from configuration, so the same build works
/// on localhost and on the deployed site.
/// </summary>
public class AppLinkBuilder : IAppLinkBuilder
{
    private readonly string _publicBaseUrl;

    public AppLinkBuilder(IConfiguration configuration)
    {
        _publicBaseUrl = (configuration["App:PublicBaseUrl"] ?? "http://localhost:5080").TrimEnd('/');
    }

    public string PublicBaseUrl => _publicBaseUrl;

    public string BuildEquipmentScanUrl(string qrToken) =>
        $"{_publicBaseUrl}/equipment/{qrToken}";
}
