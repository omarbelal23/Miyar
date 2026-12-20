using Microsoft.AspNetCore.DataProtection;
using Miyar.Application.Abstractions;

namespace Miyar.Api.Services;

/// <summary>
/// Encrypts stored credentials with the host's data protection keys. The keys live on disk under
/// App_Data so a deploy that only adds files does not invalidate them.
/// </summary>
public class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("Miyar.Secrets.v1");
    }

    public string Protect(string plainText) =>
        string.IsNullOrEmpty(plainText) ? string.Empty : _protector.Protect(plainText);

    public string Unprotect(string protectedText)
    {
        if (string.IsNullOrEmpty(protectedText))
        {
            return string.Empty;
        }

        try
        {
            return _protector.Unprotect(protectedText);
        }
        catch (Exception)
        {
            // A key that no longer exists (a fresh host, a wiped App_Data) must not break the app:
            // the admin simply re-enters the password in the settings screen.
            return string.Empty;
        }
    }
}
