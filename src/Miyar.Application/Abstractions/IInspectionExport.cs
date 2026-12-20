using Miyar.Application.Inspections;

namespace Miyar.Application.Abstractions;

/// <summary>
/// Turns a set of inspections into a file someone can send on: a workbook the lab keeps, or a
/// printable report for a meeting or an audit.
/// </summary>
public interface IInspectionExport
{
    byte[] ToWorkbook(IReadOnlyList<InspectionDto> rows, bool arabic);

    byte[] ToReport(IReadOnlyList<InspectionDto> rows, bool arabic, DateTime generatedAtUtc);
}
