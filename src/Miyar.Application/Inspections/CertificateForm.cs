namespace Miyar.Application.Inspections;

/// <summary>
/// The three sheets a certificate can print on, keyed by the template code the record stores.
/// The code is what the paper carries in its corner; the key is what the screens name it by.
/// A record with no code is not one of the three: nothing was chosen when it was issued, so the
/// screen shows a dash rather than claiming the default.
/// </summary>
public static class CertificateForm
{
    public const string AccreditedCode = "F/AD.P/11/03";
    public const string UnaccreditedCode = "F/AD.P/11/01";
    public const string InternalCode = "N/523/4-A";

    public static string? KeyFor(string? code) => code switch
    {
        AccreditedCode => "accredited",
        UnaccreditedCode => "unaccredited",
        InternalCode => "internal",
        _ => null
    };
}
