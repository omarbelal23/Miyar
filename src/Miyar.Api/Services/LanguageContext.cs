using Miyar.Application.Localization;

namespace Miyar.Api.Services;

/// <summary>
/// Reads the language of the request from the Accept-Language header.
/// Arabic is the default: this is an Arabic-first product, and English is the second language,
/// not the other way round. A missing or unknown header therefore means Arabic, and a client
/// asks for English with "Accept-Language: en".
/// </summary>
public class LanguageContext : ILanguageContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LanguageContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Language Current
    {
        get
        {
            var header = _httpContextAccessor.HttpContext?.Request.Headers.AcceptLanguage.ToString();

            if (string.IsNullOrWhiteSpace(header))
            {
                return Language.Ar;
            }

            // "ar-EG,ar;q=0.9,en;q=0.8" -> the first tag that we know wins.
            foreach (var part in header.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var tag = part.Split(';')[0].Trim().ToLowerInvariant();

                if (tag.StartsWith("ar"))
                {
                    return Language.Ar;
                }

                if (tag.StartsWith("en"))
                {
                    return Language.En;
                }
            }

            return Language.Ar;
        }
    }
}
