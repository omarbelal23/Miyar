using System.Text.RegularExpressions;
using Miyar.Application.Printables;
using Miyar.Infrastructure.Printables;
using Xunit;

namespace Miyar.Tests;

public class LabFormPdfTests
{
    private static void CopyFonts()
    {
        var source = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Miyar.Api", "Certificates", "Fonts");
        var target = Path.Combine(AppContext.BaseDirectory, "Certificates", "Fonts");
        if (!Directory.Exists(source)) return;
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source, "*.ttf"))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
        }
    }

    private static List<PrintableDevice> Devices(int count) =>
        Enumerable.Range(1, count).Select(i => new PrintableDevice(
            i,
            i % 3 == 0 ? "الإدارة العامة للمعامل معمل الوقود" : "الإدارة العامة للمعامل معمل التسليح",
            $"AR/P:{i:00}",
            "ــــــ",
            "ــــــ",
            "0 : 10",
            "رضا عبد المطلب",
            12,
            new DateTime(2027, (i % 12) + 1, 1),
            "52000",
            (i % 12) + 1,
            (i % 4) + 1,
            "% FS",
            null,
            "MPa",
            $"8653{i % 10}",
            "عداد ضغط مركز :",
            null)).ToList();

    private static int PageCount(byte[] pdf) =>
        Regex.Matches(System.Text.Encoding.ASCII.GetString(pdf), @"/Type\s*/Page[^s]").Count;

    [Fact]
    public void The_register_prints_nineteen_devices_a_page()
    {
        CopyFonts();
        var pdf = new LabFormPdfService().Register(Devices(450), new PrintableFormContext(new DateTime(2026, 12, 21), "الإدارة العامة للمعامل / معمل الضغوط", 2027));

        Assert.True(pdf.Length > 20_000, $"pdf too small: {pdf.Length}");
        Assert.Equal(24, PageCount(pdf)); // 23 pages of 19 + a last page of 13
        File.WriteAllBytes("/tmp/form-register.pdf", pdf);
    }

    [Fact]
    public void The_annual_plan_prints_nineteen_devices_a_page()
    {
        CopyFonts();
        var pdf = new LabFormPdfService().AnnualPlan(Devices(450), new PrintableFormContext(new DateTime(2026, 12, 21), "الإدارة العامة للمعامل / معمل الضغوط", 2027));

        Assert.True(pdf.Length > 20_000, $"pdf too small: {pdf.Length}");
        Assert.Equal(24, PageCount(pdf));
        File.WriteAllBytes("/tmp/form-plan.pdf", pdf);
    }
}
