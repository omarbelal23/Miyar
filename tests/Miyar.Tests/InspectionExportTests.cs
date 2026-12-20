using System.IO.Compression;
using Miyar.Application.Inspections;
using Miyar.Infrastructure.Exports;
using Xunit;

namespace Miyar.Tests;

public class InspectionExportTests
{
    private static InspectionDto Row() => new(
        1, 1, "ELEC-0001", "SN-1", "0-10", "0.1", 1, "قسم", "Department", "م. أحمد", DateTime.UtcNow,
        true, 365, DateTime.UtcNow.AddDays(365), null, "MIYAR-2026-000001", false, true, 365);

    private static string SheetText(byte[] workbook)
    {
        using var zip = new ZipArchive(new MemoryStream(workbook), ZipArchiveMode.Read);
        var entry = zip.GetEntry("xl/sharedStrings.xml")!;
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    [Fact]
    public void A_capped_export_says_so_inside_the_file()
    {
        var service = new InspectionExportService();

        var capped = SheetText(service.ToWorkbook(new[] { Row() }, arabic: true, truncated: true, rowLimit: 5000));
        var complete = SheetText(service.ToWorkbook(new[] { Row() }, arabic: true));

        Assert.Contains("الحد 5000", capped);
        Assert.DoesNotContain("الحد", complete);
    }
}
