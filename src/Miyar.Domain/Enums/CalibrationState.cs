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
    OutOfService = 4,

    /// <summary>
    /// No calibration has been recorded for this device yet. It is not the same as "in service":
    /// its due date came from the register's plan sheet, not from a calibration, so nothing about
    /// it has been established by this system. The word says record, not certificate - the absence
    /// is the system's age, not the lab's neglect.
    /// </summary>
    NotRecorded = 5
}
