using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Enums;

namespace Miyar.Application.Printables;

/// <summary>
/// Builds the two printables from the live register. The order is the register's own order
/// (device code, then label) so a printed page and the workbook a lab already keeps agree.
/// </summary>
public class PrintablesService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ILabFormPdf _pdf;

    public PrintablesService(IApplicationDbContext db, ICurrentUser currentUser, ILabFormPdf pdf)
    {
        _db = db;
        _currentUser = currentUser;
        _pdf = pdf;
    }

    public async Task<PrintableDocument> RegisterAsync(DateTime? issueDate, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var devices = await LoadAsync(cancellationToken);
        var context = new PrintableFormContext(issueDate ?? DateTime.UtcNow, "الإدارة العامة للمعامل / معمل الضغوط", DateTime.UtcNow.Year);

        var bytes = _pdf.Register(devices, context);
        return new PrintableDocument(bytes, $"miyar-register-{context.IssueDate:yyyyMMdd}.pdf", "application/pdf");
    }

    public async Task<PrintableDocument> AnnualPlanAsync(int? year, DateTime? issueDate, CancellationToken cancellationToken)
    {
        RequireAdmin();

        var planYear = year ?? DateTime.UtcNow.Year;
        var devices = await LoadAsync(cancellationToken);
        // The sheet carries every device in the lab, so its header names the administration and no
        // single lab: a header that said "pressure lab" over electrical devices is a contradiction
        // the reader has to resolve.
        var context = new PrintableFormContext(issueDate ?? DateTime.UtcNow, "الإدارة العامة للمعامل", planYear);

        var bytes = _pdf.AnnualPlan(devices, context);
        return new PrintableDocument(bytes, $"miyar-annual-plan-{planYear}.pdf", "application/pdf");
    }

    private void RequireAdmin()
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }
    }

    private async Task<IReadOnlyList<PrintableDevice>> LoadAsync(CancellationToken cancellationToken)
    {
        var rows = await _db.Equipment
            .AsNoTracking()
            .Where(e => !e.IsArchived)
            .OrderBy(e => e.DeviceCode == null)
            .ThenBy(e => e.DeviceCode)
            .ThenBy(e => e.Label)
            .Select(e => new
            {
                e.Label,
                e.DeviceCode,
                e.PartNumber,
                e.SerialNumber,
                e.Range,
                e.ResponsibleName,
                e.IntervalMonths,
                e.NextDueAtUtc,
                e.CentreCode,
                e.DueMonth,
                e.PlanWeek,
                e.AcceptanceCriteria,
                e.Resolution,
                e.Unit,
                e.ResponsibleRegisterNumber,
                e.DeviceType,
                e.CalibrationIntervalDays,
                DepartmentNameAr = e.Department!.NameAr
            })
            .ToListAsync(cancellationToken);

        return rows.Select((e, index) => new PrintableDevice(
                index + 1,
                // The description says what the device is, and it never prints a bare dash: a column
                // of dashes reads as a broken form to whoever signs it. In order: the type the
                // register recorded, then the model, then the code.
                Describe(e.DeviceType, e.PartNumber, e.DeviceCode, e.Label),
                e.DeviceCode ?? e.Label,
                Dash(e.PartNumber),
                Dash(e.SerialNumber),
                string.IsNullOrWhiteSpace(e.Range) ? "ــــــ" : e.Range,
                e.ResponsibleName,
                e.IntervalMonths ?? Math.Max(1, (int)Math.Round(e.CalibrationIntervalDays / 30d)),
                e.NextDueAtUtc,
                e.CentreCode,
                e.DueMonth,
                e.PlanWeek,
                e.AcceptanceCriteria,
                e.Resolution,
                e.Unit,
                e.ResponsibleRegisterNumber,
                e.DeviceType,
                e.PlanWeek))
            .ToList();
    }

    private static string Dash(string? value) => string.IsNullOrWhiteSpace(value) ? "ــــــ" : value;

    /// <summary>
    /// What a device is called on a printed form: its type, else its model, else its code. The same
    /// order is used wherever a description is printed, so one rule covers every sheet.
    /// </summary>
    private static string Describe(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return "ــــــ";
    }
}
