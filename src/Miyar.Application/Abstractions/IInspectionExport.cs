using Miyar.Application.Inspections;

namespace Miyar.Application.Abstractions;

/// <summary>
/// Turns a set of inspections into a file someone can send on: a workbook the lab keeps, or a
/// printable report for a meeting or an audit.
/// </summary>
/// <summary>
/// An export and the truth about it: how many rows are in the file, how many matched the filters,
/// and whether the file stops short. An export that silently drops rows is worse than no export.
/// </summary>
public sealed record InspectionExportResult(IReadOnlyList<InspectionDto> Rows, int TotalCount, int RowLimit)
{
    public bool Truncated => TotalCount > Rows.Count;
}

public interface IInspectionExport
{
    byte[] ToWorkbook(IReadOnlyList<InspectionDto> rows, bool arabic, bool truncated = false, int rowLimit = 0);

    byte[] ToReport(IReadOnlyList<InspectionDto> rows, bool arabic, DateTime generatedAtUtc, bool truncated = false, int rowLimit = 0);
}
