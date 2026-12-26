namespace Miyar.Application.Printables;

/// <summary>
/// One device as a lab form prints it. The fields are the register's own columns, not the
/// application's: a form is recognised by its columns, so they are carried here explicitly.
/// </summary>
public sealed record PrintableDevice(
    int No,
    string Description,
    string? Code,
    string? PartNumber,
    string? SerialNumber,
    string Range,
    string? User,
    int? IntervalMonths,
    DateTime? DueDate,
    string? Centre,
    int? Month,
    int? Week,
    string? Acceptance,
    string? Resolution,
    string? Unit,
    string? RegisterNumber,
    string? DeviceType,
    int? PlanWeek,
    // The months of the plan year in which this device was actually calibrated, so the printed
    // plan carries what was done as well as what is planned. A plan sheet that shows only the
    // intention is the sheet the client already has; the one they sign must show both.
    IReadOnlyList<int>? ExecutedMonths = null);

/// <summary>What is printed around the rows: the issue date, the lab and the plan year.</summary>
/// <summary>
/// What a printed form says about itself: the day it was printed, the lab, the plan year, and the
/// period it covers. The period is printed on the paper so two exports of the same form can never
/// be mistaken for one another.
/// </summary>
public sealed record PrintableFormContext(
    DateTime IssueDate,
    string LabName,
    int Year,
    int CalAreaIsPressure = 1,
    string? PeriodLabel = null);

public sealed record PrintableDocument(byte[] Content, string FileName, string ContentType);
