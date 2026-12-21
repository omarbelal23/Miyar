using System.Globalization;

namespace Miyar.Infrastructure.Formatting;

/// <summary>
/// Dates as they are printed on paper: "21 ديسمبر 2026", the same shape the screen shows.
/// The certificate and the exports used to print ISO dates ("2026-12-21"), which is not how
/// the lab writes a date and reads backwards to anyone who is not a programmer.
///
/// Everything is converted to the lab's own time first. A calibration recorded at 00:30 in
/// Cairo is stored as 22:30 UTC the day before, and printing the stored value would put the
/// wrong day on a certificate.
/// </summary>
public static class PrintedDate
{
    private static readonly string[] Months =
    {
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    };

    private static readonly TimeZoneInfo LabZone = ResolveLabZone();

    /// <summary>
    /// A right-to-left mark leads every printed date. Without it a PDF renderer lays the line out
    /// left to right and "18 ديسمبر 2026" comes out as "18 2026 ديسمبر".
    /// </summary>
    private const string Rtl = "\u200F";

    /// <summary>The date on its own, in the lab's calendar.</summary>
    public static string Day(DateTime value)
    {
        var local = InLabZone(value);
        return string.Create(CultureInfo.InvariantCulture, $"{Rtl}{local.Day} {Months[local.Month - 1]} {local.Year}");
    }

    /// <summary>The date with the clock time, for a stamp on a report.</summary>
    public static string DayTime(DateTime value)
    {
        var local = InLabZone(value);
        return string.Create(CultureInfo.InvariantCulture, $"{Rtl}{local.Day} {Months[local.Month - 1]} {local.Year}، {local:HH:mm}");
    }

    /// <summary>Numbers keep Latin digits everywhere; this only fixes the zone.</summary>
    public static DateTime InLabZone(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return TimeZoneInfo.ConvertTimeFromUtc(utc, LabZone);
    }

    private static TimeZoneInfo ResolveLabZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Try the next identifier; the fallback below is only two hours off at worst.
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("lab", TimeSpan.FromHours(2), "Lab", "Lab");
    }
}
