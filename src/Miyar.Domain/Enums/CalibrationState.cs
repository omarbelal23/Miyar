namespace Miyar.Domain.Enums;

/// <summary>
/// The calibration state of a device at a given moment. It is calculated from
/// NextDueAtUtc and IsOutOfService, never stored as a column, so it can never go stale.
/// </summary>
public enum CalibrationState
{
    InService = 1,
    DueSoon = 2,
    Overdue = 3,
    OutOfService = 4
}
