namespace Miyar.Application.Abstractions;

/// <summary>
/// Builds the absolute link encoded inside a device QR code, so the URL lives in configuration
/// and not inside the QR printing code.
/// </summary>
public interface IAppLinkBuilder
{
    string BuildEquipmentScanUrl(string qrToken);
}
