namespace Miyar.Application.Abstractions;

public interface IQrCodeService
{
    /// <summary>Renders a QR code for the payload and returns PNG bytes.</summary>
    byte[] CreatePng(string payload, int pixelsPerModule = 10);
}
