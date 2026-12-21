namespace Miyar.Application.Common;

/// <summary>
/// The lab's clock. A device is due when its due date has passed on the lab's own calendar, not on
/// UTC's: at 00:30 in Cairo the dashboard used to still be on yesterday, so it called a device due
/// today "due soon" while the report - which already worked in lab time - called the same device
/// overdue. One clock for both, and it is the lab's.
/// </summary>
public static class LabClock
{
    public static readonly TimeZoneInfo Zone = Resolve();

    /// <summary>The instant the lab's current day began, in UTC - the line between overdue and due soon.</summary>
    public static DateTime StartOfTodayUtc(DateTime utcNow) =>
        TimeZoneInfo.ConvertTimeToUtc(TimeZoneInfo.ConvertTimeFromUtc(utcNow, Zone).Date, Zone);

    /// <summary>The lab's local date and time for an instant.</summary>
    public static DateTime Local(DateTime utcNow) => TimeZoneInfo.ConvertTimeFromUtc(utcNow, Zone);

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Try the next id; the IANA name is not present on every host.
            }
            catch (InvalidTimeZoneException)
            {
                // Same.
            }
        }

        return TimeZoneInfo.Utc;
    }
}
