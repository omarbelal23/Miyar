namespace Miyar.Application.Imports;

/// <summary>What kind of workbook the file turned out to be.</summary>
public static class ImportKinds
{
    /// <summary>The equipment register (حصر): one row per device, the source of truth for identity.</summary>
    public const string Register = "register";

    /// <summary>The calibration plan / follow-up (خطة / متابعة): the same devices with their months.</summary>
    public const string FollowUp = "followup";

    /// <summary>A plain CSV with the register's own column names.</summary>
    public const string Csv = "csv";

    /// <summary>The register file used to fill fields on devices that are already there.</summary>
    public const string Fill = "fill";
}

/// <summary>Why one row of the file did not become a device. Row is the line in the sheet, so he can open it and fix it.</summary>
public sealed record ImportSkip(int Row, string? Code, string Reason, string? Detail);

/// <summary>A person moved from an archived workshop department to the lab that calibrates it.</summary>
public sealed record ImportUserMove(string Username, string? FullName, string FromDepartment, string ToDepartment);

public sealed record ImportResult(
    string Kind,
    string? Sheet,
    int RowsRead,
    int Created,
    int Updated,
    int Skipped,
    int Departments,
    int Matched,
    int ExecutedMarks,
    int Year,
    int TypesFilled,
    IReadOnlyList<ImportSkip> SkippedRows,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> ArchivedDepartments,
    IReadOnlyList<ImportUserMove> UserMoves);

/// <summary>The file is not a workbook this importer can read. The message says what it expected instead.</summary>
public sealed class ImportFormatException : Exception
{
    public ImportFormatException(string message) : base(message)
    {
    }
}

/// <summary>One device as the source file states it, before anything is written.</summary>
internal sealed class RegisterRow
{
    public int SourceRow { get; set; }
    public int Page { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? DeviceType { get; set; }
    public string? Model { get; set; }
    public string? Serial { get; set; }
    public string? RangeRaw { get; set; }
    public string? Unit { get; set; }
    public string? Responsible { get; set; }
    public string? ResponsibleRegister { get; set; }
    public int? IntervalMonths { get; set; }
    public DateTime? DueDate { get; set; }
    public int? PlanMonth { get; set; }
    public string? Centre { get; set; }
    public int? Week { get; set; }
    public string? Acceptance { get; set; }
    public string? Resolution { get; set; }
    public int? Year { get; set; }
}
