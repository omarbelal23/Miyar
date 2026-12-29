using System.Net;
using Miyar.Application.Common;

namespace Miyar.Api.Pages;

/// <summary>
/// The organisation line the public pages carry. It prints whatever identity the deployment was
/// configured with, and carries no mark at all when the configuration names none, which is how a
/// demonstration build publishes a laboratory that does not exist.
/// </summary>
internal static class OrgLine
{
    public static string Html()
    {
        var mark = string.IsNullOrWhiteSpace(OrgIdentity.LogoFileName)
            ? string.Empty
            : "<img class=\"org-mark\" src=\"/aoi-logo.png\" alt=\"\" />";

        var name = WebUtility.HtmlEncode(OrgIdentity.NameAr);
        var units = WebUtility.HtmlEncode(OrgIdentity.UnitsAr);

        return $"<div class=\"org-line\">{mark}<span class=\"org-name\"><b>{name}</b>{units}</span></div>";
    }
}
