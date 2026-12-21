using Miyar.Application.Printables;

namespace Miyar.Application.Abstractions;

/// <summary>
/// The two printables the lab works on: the equipment register (ن/202/52) and the annual
/// calibration plan (ن/200/52). Both are generated from live data, 19 devices per page.
/// </summary>
public interface ILabFormPdf
{
    byte[] Register(IReadOnlyList<PrintableDevice> devices, PrintableFormContext context);

    byte[] AnnualPlan(IReadOnlyList<PrintableDevice> devices, PrintableFormContext context);
}
