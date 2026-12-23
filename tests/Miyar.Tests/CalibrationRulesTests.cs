using Miyar.Domain.Entities;
using Miyar.Domain.Enums;
using Xunit;

namespace Miyar.Tests;

/// <summary>
/// The date rule is the heart of the system, so it is tested on its own,
/// with no database and no HTTP.
/// </summary>
public class CalibrationRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_fresh_calibration_sets_the_due_date_from_the_interval()
    {
        var device = new Equipment();

        device.ApplyCalibration(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 365);

        Assert.Equal(new DateTime(2027, 12, 1, 0, 0, 0, DateTimeKind.Utc), device.NextDueAtUtc);
        Assert.Equal(CalibrationState.InService, device.StateAt(Now));
    }

    [Fact]
    public void A_device_inside_the_window_is_due_soon()
    {
        var device = new Equipment();
        device.ApplyCalibration(Now.AddDays(-350), 365);

        Assert.Equal(CalibrationState.DueSoon, device.StateAt(Now));
    }

    [Fact]
    public void A_device_past_its_due_date_is_overdue()
    {
        var device = new Equipment();
        device.ApplyCalibration(Now.AddDays(-400), 365);

        Assert.Equal(CalibrationState.Overdue, device.StateAt(Now));
    }

    [Fact]
    public void Out_of_service_wins_over_the_dates()
    {
        var device = new Equipment { IsOutOfService = true };
        device.ApplyCalibration(Now, 365);

        Assert.Equal(CalibrationState.OutOfService, device.StateAt(Now));
    }

    [Fact]
    public void A_device_with_no_calibration_record_is_its_own_state()
    {
        // The plan sheet gives a device a due date before anything has been calibrated, so "in
        // service" would be a claim about a calibration this system has never seen. It is a device
        // with no record yet - not the same thing as a lab that let it lapse.
        var device = new Equipment { NextDueAtUtc = Now.AddDays(300) };

        Assert.Null(device.LastCalibratedAtUtc);
        Assert.Equal(CalibrationState.NotRecorded, device.StateAt(Now));
    }

    [Fact]
    public void A_device_with_a_record_keeps_its_calendar_state()
    {
        var device = new Equipment
        {
            LastCalibratedAtUtc = Now.AddDays(-10),
            NextDueAtUtc = Now.AddDays(300)
        };

        Assert.Equal(CalibrationState.InService, device.StateAt(Now));
    }
}
