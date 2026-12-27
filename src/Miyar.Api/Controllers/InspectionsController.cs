using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Inspections;

namespace Miyar.Api.Controllers;

/// <summary>
/// Inspections and the certificates they produce. Reading is scoped by department like every
/// other list; recording an inspection is open to any signed-in user in that department.
/// </summary>
[ApiController]
[Route("api/inspections")]
[Authorize]
public class InspectionsController : ControllerBase
{
    private readonly InspectionService _service;
    private readonly ICertificatePdf _certificatePdf;
    private readonly Miyar.Infrastructure.Certificates.CalibrationFormPdfService _calibrationFormPdf;
    private readonly IAppLinkBuilder _linkBuilder;
    private readonly IInspectionExport _export;

    public InspectionsController(
        InspectionService service,
        ICertificatePdf certificatePdf,
        IAppLinkBuilder linkBuilder,
        IInspectionExport export,
        Miyar.Infrastructure.Certificates.CalibrationFormPdfService calibrationFormPdf)
    {
        _service = service;
        _certificatePdf = certificatePdf;
        _linkBuilder = linkBuilder;
        _export = export;
        _calibrationFormPdf = calibrationFormPdf;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InspectionDto>>> GetAll(
        [FromQuery] int? equipmentId,
        [FromQuery] int? departmentId,
        [FromQuery] string? search,
        [FromQuery] string? result,
        [FromQuery] bool mine = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(new InspectionQuery(equipmentId, departmentId, search, result, mine, page, pageSize), cancellationToken));

    /// <summary>
    /// The same list the screen is showing, as a file: a workbook to keep, or a PDF to print.
    /// The filters are the screen's filters, so the export never disagrees with what is on screen.
    /// </summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] int? equipmentId,
        [FromQuery] int? departmentId,
        [FromQuery] string? search,
        [FromQuery] string? result,
        [FromQuery] bool mine = false,
        [FromQuery] string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var rows = await _service.ExportAsync(
            new InspectionQuery(equipmentId, departmentId, search, result, mine, 1, 200),
            cancellationToken);

        var arabic = !Request.Headers.AcceptLanguage.ToString()
            .StartsWith("en", StringComparison.OrdinalIgnoreCase);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");

        Response.Headers["X-Export-Rows"] = rows.Rows.Count.ToString();
        Response.Headers["X-Export-Total"] = rows.TotalCount.ToString();
        Response.Headers["X-Export-Truncated"] = rows.Truncated ? "true" : "false";

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            var pdf = _export.ToReport(rows.Rows, arabic, DateTime.UtcNow, rows.Truncated, rows.RowLimit);
            return File(pdf, "application/pdf", $"miyar-inspections-{stamp}.pdf");
        }

        var workbook = _export.ToWorkbook(rows.Rows, arabic, rows.Truncated, rows.RowLimit);
        return File(
            workbook,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"miyar-inspections-{stamp}.xlsx");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InspectionDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Looks a certificate up by the number printed on it.</summary>
    [HttpGet("certificate/{certificateNumber}")]
    public async Task<ActionResult<InspectionDto>> GetByCertificate(string certificateNumber, CancellationToken cancellationToken) =>
        Ok(await _service.GetByCertificateAsync(certificateNumber, cancellationToken));

    [HttpGet("stats")]
    public async Task<ActionResult<InspectionStatsDto>> Stats(CancellationToken cancellationToken) =>
        Ok(await _service.GetStatsAsync(cancellationToken));

    /// <summary>The printable certificate for one inspection, as an A4 PDF.</summary>
    [HttpGet("{id:int}/certificate.pdf")]
    public async Task<IActionResult> Certificate(int id, CancellationToken cancellationToken)
    {
        var certificate = await _service.GetCertificateAsync(id, cancellationToken);
        var pdf = _certificatePdf.Render(certificate);
        return File(pdf, "application/pdf", $"{certificate.CertificateNumber}.pdf");
    }

    /// <summary>
    /// The lab's own form for this inspection, printed from the template the job was issued under.
    /// One button in the app, one download here; the same call reprints an old certificate.
    /// </summary>
    [HttpGet("{id:int}/form.pdf")]
    public async Task<IActionResult> Form(int id, CancellationToken cancellationToken)
    {
        var data = await _service.GetFormDataAsync(id, cancellationToken);
        var pdf = _calibrationFormPdf.Render(data);
        return File(pdf, "application/pdf", $"{data.CertificateNumber}.pdf");
    }

    [HttpPost]
    public async Task<ActionResult<InspectionDto>> Create(CreateInspectionRequest request, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>
    /// Records which form an already-issued certificate printed on. For the records that predate the
    /// rule that a form must be chosen: one press, and the record stops being ambiguous.
    /// </summary>
    [HttpPost("{id:int}/form")]
    /// <summary>
    /// Cancels a certificate. Administrator only: the record keeps its row and its number, is marked
    /// cancelled with the reason, and the device's dates are recomputed from the last certificate
    /// that still stands. Nothing is deleted, and the number is never issued again.
    /// </summary>
    [HttpPost("{id:int}/void")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<InspectionDto>> Void(
        int id,
        [FromBody] VoidInspectionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _service.VoidAsync(id, request.Reason, cancellationToken));

    public async Task<ActionResult<InspectionDto>> SetForm(
        int id,
        [FromBody] SetInspectionFormRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _service.SetFormAsync(id, request.Code, cancellationToken));
}

/// <summary>The form a record's certificate printed on, named by its template code.</summary>
public sealed record SetInspectionFormRequest(string? Code);
