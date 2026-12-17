namespace Miyar.Application.Localization;

/// <summary>The two languages the product owns. Arabic is the default.</summary>
public enum Language
{
    Ar = 1,
    En = 2
}

/// <summary>Which language the current request is in, resolved once from Accept-Language.</summary>
public interface ILanguageContext
{
    Language Current { get; }
}
