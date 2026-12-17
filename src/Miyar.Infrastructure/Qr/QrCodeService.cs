using Miyar.Application.Abstractions;
using QRCoder;

namespace Miyar.Infrastructure.Qr;

/// <summary>
/// Renders QR codes as PNG bytes. It stays behind IQrCodeService so the QR library
/// can be swapped without touching the application layer.
/// </summary>
public class QrCodeService : IQrCodeService
{
    public byte[] CreatePng(string payload, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);

        var png = new PngByteQRCode(data);
        return png.GetGraphic(pixelsPerModule);
    }
}
