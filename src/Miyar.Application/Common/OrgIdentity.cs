namespace Miyar.Application.Common;

/// <summary>
/// The organisation's name as every sheet and public page prints it. A real deployment leaves the
/// section absent and gets the laboratory's own letterhead; a demonstration build points the same
/// four lines at an invented laboratory, so nothing it publishes names a real entity.
/// </summary>
public static class OrgIdentity
{
    private static readonly string[] DefaultAr =
    {
        "الهيئة العربية للتصنيع",
        "مصنع الطائرات",
        "قطاع الجودة",
        "الإدارة العامة للمعامل"
    };

    private static readonly string[] DefaultEn = { "A.O. I", "A.C. F", "Quality Sector", "Gen Department Lab" };

    public static string[] LetterheadAr { get; private set; } = DefaultAr;

    public static string[] LetterheadEn { get; private set; } = DefaultEn;

    /// <summary>File name inside the Certificates folder. Empty means the sheet carries no mark.</summary>
    public static string LogoFileName { get; private set; } = "aoi-logo.png";

    public static string NameAr => LetterheadAr.FirstOrDefault() ?? string.Empty;

    public static string NameEn => LetterheadEn.FirstOrDefault() ?? string.Empty;

    public static string UnitsAr => string.Join(" · ", LetterheadAr.Skip(1));

    public static string UnitsEn => string.Join(" · ", LetterheadEn.Skip(1));

    /// <summary>
    /// Called once at startup with what the configuration holds. Null or empty leaves the real
    /// laboratory's own letterhead in place, so an ordinary deployment is unaffected.
    /// </summary>
    public static void Configure(string[]? letterheadAr, string[]? letterheadEn, string? logoFileName)
    {
        if (letterheadAr is { Length: > 0 })
        {
            LetterheadAr = letterheadAr;
        }

        if (letterheadEn is { Length: > 0 })
        {
            LetterheadEn = letterheadEn;
        }

        if (logoFileName is not null)
        {
            LogoFileName = logoFileName;
        }
    }
}
