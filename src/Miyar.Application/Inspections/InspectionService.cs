using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Certificates;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Application.Settings;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;

namespace Miyar.Application.Inspections;

/// <summary>
/// Inspections are the heart of the product: they are what a lab signs, what a certificate is
/// printed from, and what moves a device's due date. The rules live here, once:
/// a passed inspection recalibrates the device and puts it back in service; a failed one takes
/// the device out of service until something passes.
/// </summary>
public class InspectionService
{
    private const int MaxValidityDays = 3650;
    private const int MaxNotesLength = 2000;

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAppLinkBuilder _links;

    public InspectionService(IApplicationDbContext db, ICurrentUser currentUser, IAppLinkBuilder links)
    {
        _db = db;
        _currentUser = currentUser;
        _links = links;
    }

    public async Task<PagedResult<InspectionDto>> ListAsync(InspectionQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var rows = _db.Inspections
            .AsNoTracking()
            .Include(i => i.Equipment)
            .Include(i => i.Department)
            .AsQueryable();

        if (!_currentUser.IsAdmin)
        {
            var departmentId = _currentUser.DepartmentId
                ?? throw new ForbiddenException(MessageKeys.AuthNoDepartment);
            rows = rows.Where(i => i.DepartmentId == departmentId);
        }
        else if (query.DepartmentId is not null)
        {
            rows = rows.Where(i => i.DepartmentId == query.DepartmentId.Value);
        }

        if (query.EquipmentId is not null)
        {
            rows = rows.Where(i => i.EquipmentId == query.EquipmentId.Value);
        }

        // "What I recorded": the inspector's own work, whatever department is on screen. The
        // overview shows it so a person can see their last calibration land, not someone else's.
        if (query.Mine)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            {
                throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
            }

            var me = _currentUser.UserId.Value;
            rows = rows.Where(i => i.InspectorUserId == me);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(i =>
                i.CertificateNumber.Contains(term) ||
                i.Equipment!.Label.Contains(term) ||
                i.Equipment!.SerialNumber.Contains(term) ||
                i.InspectorName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Result))
        {
            rows = query.Result.Trim().ToLowerInvariant() switch
            {
                "pass" or "passed" => rows.Where(i => i.Passed),
                "fail" or "failed" => rows.Where(i => !i.Passed),
                _ => throw new ValidationException(MessageKeys.EquipmentStateInvalid)
            };
        }

        var total = await rows.CountAsync(cancellationToken);

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 200 ? 20 : query.PageSize;

        var items = await rows
            .OrderByDescending(i => i.InspectedAtUtc)
            .ThenByDescending(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new InspectionDto(
                i.Id,
                i.EquipmentId,
                i.Equipment!.Label,
                i.Equipment!.SerialNumber,
                i.Equipment!.Range,
                i.Equipment!.Accuracy,
                i.DepartmentId,
                i.Department!.NameAr,
                i.Department!.NameEn,
                i.InspectorName,
                i.InspectedAtUtc,
                i.Passed,
                i.ValidityDays,
                i.NextDueAtUtc,
                i.Notes,
                i.CertificateNumber,
                i.DeviceWasOutOfService,
                i.Equipment!.NextDueAtUtc == i.NextDueAtUtc,
                DaysBetween(Miyar.Application.Common.LabClock.StartOfTodayUtc(now), i.NextDueAtUtc),
                i.CertificateTemplateCode,
                i.CertificateTemplateCode == CertificateForm.AccreditedCode ? "accredited"
                    : i.CertificateTemplateCode == CertificateForm.UnaccreditedCode ? "unaccredited"
                    : i.CertificateTemplateCode == CertificateForm.InternalCode ? "internal"
                    : null,
                i.VoidedAtUtc != null,
                i.VoidedAtUtc,
                i.VoidedByName,
                i.VoidReason))
            .ToListAsync(cancellationToken);

        return new PagedResult<InspectionDto>(items, page, pageSize, total);
    }

    /// <summary>
    /// Every inspection matching the current filters, for an export. It pages through the same
    /// query the screen uses, so the file always matches what the user is looking at.
    /// </summary>
    public async Task<InspectionExportResult> ExportAsync(InspectionQuery query, CancellationToken cancellationToken)
    {
        const int pageSize = 200;
        const int maxRows = 5000;

        var all = new List<InspectionDto>();
        var page = 1;

        while (all.Count < maxRows)
        {
            var chunk = await ListAsync(query with { Page = page, PageSize = pageSize }, cancellationToken);
            all.AddRange(chunk.Items);

            if (chunk.Items.Count < pageSize || all.Count >= chunk.TotalCount)
            {
                break;
            }

            page++;
        }

        var total = await _db.Inspections.AsNoTracking().AsQueryable().CountAsync(cancellationToken);
        var rows = all.Count > maxRows ? all.Take(maxRows).ToList() : all;

        return new InspectionExportResult(rows, total, maxRows);
    }

    public async Task<InspectionDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var inspection = await _db.Inspections
            .AsNoTracking()
            .Include(i => i.Equipment)
            .Include(i => i.Department)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (inspection is null || !CanSee(inspection.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.InspectionNotFound, id);
        }

        return ToDto(inspection, DateTime.UtcNow);
    }

    /// <summary>
    /// Records the form an already-issued certificate printed on, for the records that predate the
    /// rule that a form must be chosen. It changes what the record says about itself and what a
    /// reprint will use from now on; it never re-renders a sheet that is already signed, and it never
    /// touches the readings, the result or the due date.
    /// </summary>
    public async Task<InspectionDto> SetFormAsync(int id, string? templateCode, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }

        var code = Trim(templateCode);
        if (code is null)
        {
            throw new ValidationException(MessageKeys.InspectionFormRequired);
        }

        var template = await _db.CertificateTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == code, cancellationToken)
            ?? throw new ValidationException(MessageKeys.InspectionFormUnknown);

        var inspection = await _db.Inspections.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (inspection is null || !CanSee(inspection.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.InspectionNotFound, id);
        }

        inspection.CertificateTemplateCode = template.Code;
        inspection.CertificateTemplateId = template.Id;
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Cancels a certificate. The record is never deleted and its number is never reissued: the row
    /// stays in the register, marked cancelled with the reason and who cancelled it, which is what
    /// an auditor expects to find. The device's due date is recomputed from the last certificate
    /// that still stands, so the device cannot keep claiming a calibration that no longer counts.
    /// </summary>
    public async Task<InspectionDto> VoidAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }

        // Cancelling a numbered certificate is an administrator's act: it withdraws a document that
        // may already be in a client's hands.
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.InspectionVoidAdminOnly);
        }

        var why = Trim(reason);
        if (why is null)
        {
            throw new ValidationException(MessageKeys.InspectionVoidReasonRequired);
        }

        var inspection = await _db.Inspections
            .Include(i => i.Equipment)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.InspectionNotFound, id);

        if (inspection.VoidedAtUtc is not null)
        {
            throw new ValidationException(MessageKeys.InspectionAlreadyVoided);
        }

        var now = DateTime.UtcNow;
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _currentUser.UserId, cancellationToken);

        inspection.VoidedAtUtc = now;
        inspection.VoidedByUserId = _currentUser.UserId;
        inspection.VoidedByName = user?.FullName ?? _currentUser.Username ?? string.Empty;
        inspection.VoidReason = why;
        inspection.UpdatedAtUtc = now;

        await RecomputeDeviceAfterVoidAsync(inspection, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// After a cancellation the device's dates come from the last certificate that still stands. If
    /// none stands, the device is back to what the register said before any calibration: the plan's
    /// month as its due date, and no "last calibrated" claim at all.
    /// </summary>
    private async Task RecomputeDeviceAfterVoidAsync(Inspection cancelled, CancellationToken cancellationToken)
    {
        var equipment = cancelled.Equipment;
        if (equipment is null)
        {
            return;
        }

        var previous = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.EquipmentId == cancelled.EquipmentId
                        && i.Id != cancelled.Id
                        && i.VoidedAtUtc == null
                        && i.Passed)
            .OrderByDescending(i => i.InspectedAtUtc)
            .ThenByDescending(i => i.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (previous is not null)
        {
            equipment.LastCalibratedAtUtc = previous.InspectedAtUtc;
            equipment.NextDueAtUtc = previous.NextDueAtUtc;
            equipment.CalibrationIntervalDays = previous.ValidityDays;
        }
        else
        {
            equipment.LastCalibratedAtUtc = null;
            equipment.CalibrationIntervalDays = 0;

            // The plan sheet's month is a due date, not a calibration: read it the way the register
            // reads it, as the end of that month.
            equipment.NextDueAtUtc = equipment.DueYear is > 0 && equipment.DueMonth is > 0
                ? new DateTime(equipment.DueYear.Value, equipment.DueMonth.Value, 1, 0, 0, 0, DateTimeKind.Utc)
                    .AddMonths(1).AddDays(-1)
                : null;
        }

        equipment.UpdatedAtUtc = DateTime.UtcNow;
    }

    public async Task<InspectionDto> GetByCertificateAsync(string certificateNumber, CancellationToken cancellationToken)
    {
        // The device is loaded on its own, not through the navigation: a required navigation joins
        // inner, and a certificate whose device row is gone would simply disappear - the page would
        // answer "no such certificate" to a sheet that exists.
        var inspection = await _db.Inspections
            .AsNoTracking()
            .Include(i => i.Department)
            .Include(i => i.Readings)
            .FirstOrDefaultAsync(i => i.CertificateNumber == certificateNumber, cancellationToken);

        if (inspection is null || !CanSee(inspection.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.CertificateNotFound, certificateNumber);
        }

        var equipment = await _db.Equipment
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == inspection.EquipmentId, cancellationToken);

        return ToDto(inspection, equipment, DateTime.UtcNow);
    }

    /// <summary>
    /// The certificate as the public verification page reads it. No sign-in and no department
    /// scope on purpose: the certificate is a printed sheet that anyone may be handed, so the
    /// number on it has to be checkable by whoever is holding it.
    /// </summary>
    public async Task<PublicCertificateDto> GetPublicCertificateAsync(
        string certificateNumber,
        CancellationToken cancellationToken)
    {
        // The device is not joined here: a required navigation joins inner, and a certificate whose
        // device row is gone would vanish - the page would tell a stranger the certificate does not
        // exist, when the truth is that its device has left the register.
        var inspection = await _db.Inspections
            .AsNoTracking()
            .Include(i => i.Department)
            .Include(i => i.Readings)
            .FirstOrDefaultAsync(i => i.CertificateNumber == certificateNumber, cancellationToken);

        if (inspection is null)
        {
            throw new NotFoundException(MessageKeys.CertificateNotFound, certificateNumber);
        }

        // A certificate whose device row is gone must not read as valid: the paper exists and the
        // device does not, and that is exactly the case where a page that says "سارية" misleads.
        var equipment = await _db.Equipment
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == inspection.EquipmentId, cancellationToken);

        var standard = ResolveStandard(inspection, equipment);

        if (equipment is null)
        {
            return new PublicCertificateDto(
                inspection.CertificateNumber,
                string.Empty,
                null,
                null,
                inspection.Department?.NameAr ?? string.Empty,
                inspection.Department?.NameEn ?? string.Empty,
                inspection.InspectorName,
                inspection.InspectedAtUtc,
                inspection.Passed,
                inspection.ValidityDays,
                inspection.NextDueAtUtc,
                inspection.CreatedAtUtc,
                false,
                null,
                standard.Name,
                inspection.UncertaintyValue,
                inspection.UncertaintyUnit,
                inspection.CoverageFactor,
                inspection.Readings
                    .OrderBy(r => r.Position)
                    .Select(r => new CertificateReadingDto(
                        r.Position, r.Point, r.ReferenceValue, r.MeasuredValue, r.ErrorValue, r.Tolerance, r.Unit, r.Passed, r.AcceptancePercent))
                    .ToList(),
                true,
                inspection.OverrideReason,
                string.IsNullOrWhiteSpace(standard.Name),
                inspection.Readings.Any(r => r.Tolerance is not null),
                Voided: inspection.VoidedAtUtc is not null,
                VoidedAtUtc: inspection.VoidedAtUtc,
                VoidedByName: inspection.VoidedByName,
                VoidReason: inspection.VoidReason);
        }

        // A certificate that has been replaced must never verify as current: the paper still exists
        // in someone's drawer, and a stranger scanning it has to learn it is out of date.
        var replacedBy = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.EquipmentId == inspection.EquipmentId && i.Id != inspection.Id)
            .Where(i => i.InspectedAtUtc > inspection.InspectedAtUtc
                        || (i.InspectedAtUtc == inspection.InspectedAtUtc && i.Id > inspection.Id))
            .OrderByDescending(i => i.InspectedAtUtc)
            .ThenByDescending(i => i.Id)
            .Select(i => i.CertificateNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return new PublicCertificateDto(
            inspection.CertificateNumber,
            equipment.Label,
            equipment.SerialNumber,
            equipment.PartNumber,
            inspection.Department?.NameAr ?? string.Empty,
            inspection.Department?.NameEn ?? string.Empty,
            inspection.InspectorName,
            inspection.InspectedAtUtc,
            inspection.Passed,
            inspection.ValidityDays,
            inspection.NextDueAtUtc,
            inspection.CreatedAtUtc,
            equipment.IsOutOfService,
            replacedBy,
            standard.Name,
            inspection.UncertaintyValue,
            inspection.UncertaintyUnit,
            inspection.CoverageFactor,
            inspection.Readings
                .OrderBy(r => r.Position)
                .Select(r => new CertificateReadingDto(
                    r.Position, r.Point, r.ReferenceValue, r.MeasuredValue, r.ErrorValue, r.Tolerance, r.Unit, r.Passed, r.AcceptancePercent))
                .ToList(),
            false,
            inspection.OverrideReason,
            string.IsNullOrWhiteSpace(standard.Name),
            inspection.Readings.Any(r => r.Tolerance is not null),
            Voided: inspection.VoidedAtUtc is not null,
            VoidedAtUtc: inspection.VoidedAtUtc,
            VoidedByName: inspection.VoidedByName,
            VoidReason: inspection.VoidReason);
    }

    /// <summary>
    /// The printed form for a certificate number, for the public verification page. No department
    /// scope: the sheet in the reader's hand is the authority, and the caller has already checked
    /// the code printed on it.
    /// </summary>
    public async Task<CalibrationFormData> GetFormDataByCertificateAsync(
        string certificateNumber,
        CancellationToken cancellationToken)
    {
        var id = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.CertificateNumber == certificateNumber)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (id is null)
        {
            throw new NotFoundException(MessageKeys.CertificateNotFound, certificateNumber);
        }

        return await GetFormDataAsync(id.Value, cancellationToken, enforceScope: false);
    }

    /// <summary>
    /// Everything the printed form needs, gathered once. The template stored on the inspection
    /// decides which blocks appear, so a certificate reprinted later prints the form it was issued
    /// on - not today's default.
    /// </summary>
    public async Task<CalibrationFormData> GetFormDataAsync(
        int id,
        CancellationToken cancellationToken,
        bool enforceScope = true)
    {
        var inspection = await _db.Inspections
            .AsNoTracking()
            .Include(i => i.Equipment)
            .Include(i => i.Department)
            .Include(i => i.Readings)
            .Include(i => i.Signatures)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (inspection is null || (enforceScope && !CanSee(inspection.DepartmentId)))
        {
            throw new NotFoundException(MessageKeys.InspectionNotFound, id);
        }

        // A certificate is a snapshot. Everything it printed was captured when it was issued, and
        // this reads that capture back - so a later change to a template, a device or a lab's
        // settings cannot rewrite a document that is already in someone's hands.
        if (!string.IsNullOrWhiteSpace(inspection.PrintSnapshotJson))
        {
            var captured = System.Text.Json.JsonSerializer.Deserialize<CalibrationFormData>(inspection.PrintSnapshotJson!);
            if (captured is not null)
            {
                return captured;
            }
        }

        var equipment = inspection.Equipment!;
        var department = inspection.Department;

        // The standard as a record of its own, when the lab has linked one. It is read here, not
        // copied onto the department: the record is the one place its fields live.
        var standardRecord = department?.ReferenceStandardId is int standardId
            ? await _db.ReferenceStandards.AsNoTracking().FirstOrDefaultAsync(s => s.Id == standardId, cancellationToken)
            : null;

        var template = await _db.CertificateTemplates
            .AsNoTracking()
            .Include(t => t.Signatures)
            .FirstOrDefaultAsync(t => t.Code == (inspection.CertificateTemplateCode ?? "F/AD.P/11/03"), cancellationToken)
            ?? await _db.CertificateTemplates.AsNoTracking().Include(t => t.Signatures)
                // A record that never recorded a form keeps printing the sheet it printed: the paper may
                // be signed, filed and in a client's hands, and the QR page has to show the same sheet the
                // paper shows. The forward fix is the one-press form choice on the record itself, which
                // stamps the template so it can never be ambiguous again.
                .FirstAsync(t => t.Code == "F/AD.P/11/03", cancellationToken);

        // A record that carries a snapshot printed its capture above and never reaches this line, so
        // everything here is a record with no capture: one that has not been issued yet, or one whose
        // capture failed. It prints the class the register holds today - the one captured on the row,
        // then the device's own limit, then the limit its type carries. Refusing the fallback left the
        // accuracy and the tolerance blank on a record whose type still names its class, which is a
        // certificate that cannot say what it was calibrated against.
        var accuracyClass = inspection.AccuracyClassAtIssue
            ?? equipment.AcceptancePercentFs
            ?? await TypePercentAsync(equipment.DeviceType, cancellationToken);

        var fullScale = equipment.RangeFrom is not null && equipment.RangeTo is not null
            ? equipment.RangeTo - equipment.RangeFrom
            : null;

        decimal? tolerance = accuracyClass is > 0 && fullScale is > 0
            ? Math.Round(accuracyClass.Value / 100m * fullScale.Value, 6)
            : null;

        var standard = ResolveStandard(inspection, equipment);

        // A certificate issued before per-slot names existed still carries the inspector and the
        // approver on the row itself. Those are the names that were on the paper, so they fill the
        // slots they belong to instead of the sheet printing dashes over a signed certificate.
        string? LegacyName(FormSignature slot) =>
            slot.Role.Contains("Approved", StringComparison.OrdinalIgnoreCase)
                ? inspection.ApprovedByName
                : slot.Role.Contains("Calibrated", StringComparison.OrdinalIgnoreCase)
                    ? inspection.InspectorName
                    : null;

        var signatures = inspection.Signatures.Count > 0
            ? inspection.Signatures.OrderBy(s => s.Slot)
                .Select(s => new FormSignature(s.Slot, s.Role, s.Position, s.Name))
                .ToList()
            : template.Signatures.OrderBy(s => s.Slot)
                .Select(s => new FormSignature(s.Slot, s.Role, s.Position, null))
                .Select(s => s.Name is null ? s with { Name = LegacyName(s) } : s)
                .ToList();

        // The device's own resolution is what his Evaluation sheet prints in its "resolution" column,
        // so it travels with every point instead of being left as a dash beside a finished sheet.
        var uutResolution = ParseNumber(equipment.ResolutionValue);

        // The mean is what the deviation is measured from. A row written before the mean was stored
        // carries none, and a sheet that prints a deviation from a mean it does not show contradicts
        // itself: for one run the mean is the reading, for two it is their average.
        static decimal? MeanOf(InspectionReading r) => r.MeanValue
            ?? (r.MeasuredValue is null
                ? null
                : r.MeasuredValue2 is null
                    ? r.MeasuredValue
                    : Math.Round((r.MeasuredValue.Value + r.MeasuredValue2.Value) / 2m, 6));

        var points = inspection.Readings
            .OrderBy(r => r.Position)
            .Select(r => new FormPoint(
                r.Position, r.ReferenceValue, r.MeasuredValue, r.MeasuredValue2, r.StandardValue,
                MeanOf(r), r.HysteresisValue, r.DriftValue, r.ErrorValue, uutResolution, r.UncertaintyExpanded,
                r.UncertaintyStd, r.UncertaintyStdDrift, r.UncertaintyTemperature, r.UncertaintyStdError,
                r.UncertaintyStdResolution, r.UncertaintyZeroDeviation, r.UncertaintyHysteresis,
                r.UncertaintyUutResolution, r.UncertaintyHead, r.UncertaintyCombined,
                r.StandardValue2))
            .ToList();

        // The certificate's LABORATORY DATA block is the lab's own identity, typed once in settings,
        // not a department's: the same lab prints on every sheet whichever section did the work.
        // The customer block is the department that owns the instrument and receives the sheet - a
        // department is the customer of a calibration, and its record already carries the address,
        // telephone and fax the block asks for. It used to print null, so every certificate came off
        // the printer with no customer on it; a sheet nobody is named on cannot be filed against
        // anything. Where the department holds no address or telephone the block prints its
        // placeholder, exactly as the paper does.
        var lab = await LabPartyAsync(cancellationToken);
        var customer = new FormParty(
            department?.NameEn ?? department?.NameAr,
            department?.Address,
            department?.Telephones,
            department?.Faxes);

        return new CalibrationFormData(
            template.Code,
            template.Name,
            template.AccreditationBody,
            template.AccreditationNumber,
            template.FooterText,
            template.RequiresTwoRuns,
            template.RequiresDrift,
            template.RequiresUncertaintyBudget,
            template.EnvironmentMode,
            template.ToleranceBasis,
            inspection.CertificateNumber,
            inspection.CreatedAtUtc,
            inspection.InspectedAtUtc,
            inspection.Passed ? inspection.NextDueAtUtc : null,
            null,
            inspection.ProcedureRef ?? template.DefaultProcedure,
            // The place of calibration is the lab, and the certificate names it the way the lab names
            // itself in English. Where a department has no English name the Arabic one prints, which
            // is what the register holds for it.
            department?.NameEn ?? department?.NameAr,
            "23 ± 5 °C",
            "50 ± 30 %",
            lab,
            customer,
            new FormDevice(
                equipment.DeviceType,
                equipment.Label,
                equipment.SerialNumber,
                equipment.Range,
                equipment.Manufacture,
                equipment.ModelType,
                equipment.ResolutionValue,
                accuracyClass,
                "% FS",
                await TypeEnglishNameAsync(equipment.DeviceType, cancellationToken)),
            // The record's fields win when there is a record; the typed columns are the fallback, so
            // nothing that was already entered stops printing.
            new FormStandard(
                standardRecord is not null ? standardRecord.Description ?? standardRecord.Name : department?.ReferenceStandardDescription ?? standard.Name,
                standardRecord?.ModelType ?? department?.ReferenceStandardType,
                standardRecord?.SerialNumber ?? department?.ReferenceStandardSerial,
                standardRecord?.Uncertainty ?? department?.ReferenceStandardUncertainty,
                standardRecord?.UncertaintyUnit ?? department?.ReferenceStandardUncertaintyUnit,
                standardRecord?.Resolution ?? department?.ReferenceStandardResolution,
                // The date the standard is valid to is a claim about an instrument, so it prints only
                // from the standards register. The department's old typed field still describes the
                // standard, but it is not a registered certificate and the sheet does not vouch for
                // a validity date nobody entered there.
                standardRecord?.CertificateDueAtUtc,
                standardRecord?.Range,
                // The standard's accuracy comes from the record and nowhere else: it is never the
                // uncertainty, and never computed. A record without one prints the dash.
                standardRecord?.Accuracy,
                standardRecord?.AccuracyUnit),
            inspection.TemperatureC,
            inspection.HumidityPercent,
            inspection.TemperatureStartC,
            inspection.TemperatureEndC,
            inspection.ZeroBeforeM1,
            inspection.ZeroBeforeM2,
            inspection.ZeroAfterThirdRun,
            inspection.ReferenceZeroDeviation,
            points,
            signatures,
            tolerance,
            accuracyClass,
            equipment.Unit,
            inspection.PreviousCertificateNumber,
            inspection.PreviousCertificateDateUtc,
            null,
            null,
            string.IsNullOrWhiteSpace(standard.Name)
            && string.IsNullOrWhiteSpace(department?.ReferenceStandardName)
            && string.IsNullOrWhiteSpace(department?.ReferenceStandardDescription),
            inspection.Readings.Any(r => r.Tolerance is not null),
            template.RequiresUncertaintyBudget && inspection.Readings.Any(r => r.UncertaintyCombined is null),
            template.RequiresUncertaintyBudget ? Unevaluated(inspection.Readings) : null,
            standardRecord?.CalibratedBy,
            standardRecord?.CertificateIssuedAtUtc,
            standardRecord?.CertificateNumber);
    }

    /// <summary>
    /// Which budget components nobody evaluated, named as the sheet names them. A component with a
    /// value of zero is evaluated and contributes nothing; a component with no value at all is a
    /// hole, and the certificate says which holes it has instead of totalling around them.
    /// </summary>
    private static IReadOnlyList<string> Unevaluated(IEnumerable<InspectionReading> readings)
    {
        var first = readings.OrderBy(r => r.Position).FirstOrDefault();
        if (first is null)
        {
            return Array.Empty<string>();
        }

        var missing = new List<string>();
        if (first.UncertaintyStd is null) missing.Add("U st");
        if (first.UncertaintyStdDrift is null) missing.Add("U st, Drift");
        if (first.UncertaintyTemperature is null) missing.Add("U temp");
        if (first.UncertaintyStdError is null) missing.Add("U st,error");
        if (first.UncertaintyStdResolution is null) missing.Add("U st,res");
        if (first.UncertaintyZeroDeviation is null) missing.Add("U zero dev");
        if (first.UncertaintyHysteresis is null) missing.Add("U hysteresis");
        if (first.UncertaintyUutResolution is null) missing.Add("U uut,res");
        if (first.UncertaintyHead is null) missing.Add("U head");
        return missing;
    }

    /// <summary>One component over its divisor, or null when the component was never recorded.</summary>
    private static decimal? Divide(decimal? value, decimal divisor) =>
        value is null || divisor == 0 ? null : value.Value / divisor;

    /// <summary>
    /// The uncertainty components the lab's own records supply. Everything not recorded stays null
    /// rather than zero: an absent component prints "—" and is left out of the root sum square, so
    /// the reported uncertainty never claims a certainty the lab did not establish.
    /// </summary>
    /// <summary>The first number in a text like "0.1 MPa", or null when the text holds none.</summary>
    private static decimal? ParseNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var match = System.Text.RegularExpressions.Regex.Match(value, @"-?\d+(?:[.,]\d+)?");
        return match.Success && decimal.TryParse(match.Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private async Task<(decimal? Std, decimal? StdDrift, decimal? Temperature, decimal? StdError, decimal? StdResolution, decimal? UutResolution, decimal? Head)> BuildBudgetAsync(
        Equipment equipment,
        CreateInspectionRequest request,
        Inspection inspection,
        CancellationToken cancellationToken)
    {
        var department = await _db.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == equipment.DepartmentId, cancellationToken);

        static decimal? Parse(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var match = System.Text.RegularExpressions.Regex.Match(value, @"-?\d+(?:[.,]\d+)?");
            return match.Success && decimal.TryParse(match.Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        return (
            department?.ReferenceStandardUncertainty,
            request.BudgetStdDrift,
            request.BudgetTemperature,
            request.BudgetStdError,
            Parse(department?.ReferenceStandardResolution),
            Parse(equipment.ResolutionValue),
            request.BudgetHead);
    }

    /// <summary>The percentage a device's type carries, or null when nobody has decided it.</summary>
    /// <summary>
    /// The laboratory's identity as it prints: the English name and address where the lab has given
    /// them, the Arabic otherwise, and the telephone and fax lines as typed.
    /// </summary>
    /// <summary>
    /// A blank copy of one of the lab's three forms, carrying this device's data.
    ///
    /// The lab prints these to fill in by hand. Most of the register has never been calibrated, and
    /// a form that cannot be printed until a calibration exists is a form nobody can use, so nothing
    /// here is issued: no certificate number, no issue date, no readings. Everything the register
    /// does hold about the device is in its cell.
    /// </summary>
    public async Task<CalibrationFormData> GetBlankFormAsync(
        int equipmentId,
        string templateCode,
        CancellationToken cancellationToken)
    {
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == equipmentId, cancellationToken);

        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, equipmentId);
        }

        var template = await _db.CertificateTemplates
            .AsNoTracking()
            .Include(t => t.Signatures)
            .FirstOrDefaultAsync(t => t.Code == templateCode, cancellationToken)
            ?? await _db.CertificateTemplates.AsNoTracking().Include(t => t.Signatures)
                .FirstAsync(t => t.Code == CertificateForm.AccreditedCode, cancellationToken);

        var department = equipment.Department;

        var standardRecord = department?.ReferenceStandardId is int standardId
            ? await _db.ReferenceStandards.AsNoTracking().FirstOrDefaultAsync(s => s.Id == standardId, cancellationToken)
            : null;

        var accuracyClass = equipment.AcceptancePercentFs
            ?? await TypePercentAsync(equipment.DeviceType, cancellationToken);

        var fullScale = equipment.RangeFrom is not null && equipment.RangeTo is not null
            ? equipment.RangeTo - equipment.RangeFrom
            : null;

        var tolerance = accuracyClass is > 0 && fullScale is > 0
            ? Math.Round(accuracyClass.Value / 100m * fullScale.Value, 6)
            : (decimal?)null;

        var lab = await LabPartyAsync(cancellationToken);

        return new CalibrationFormData(
            TemplateCode: template.Code,
            TemplateName: template.Name,
            AccreditationBody: template.AccreditationBody,
            AccreditationNumber: template.AccreditationNumber,
            FooterText: template.FooterText,
            TwoRuns: template.RequiresTwoRuns,
            Drift: template.RequiresDrift,
            Budget: template.RequiresUncertaintyBudget,
            EnvironmentMode: template.EnvironmentMode,
            ToleranceBasis: template.ToleranceBasis,
            // A number is issued to a certificate, not to a blank form.
            CertificateNumber: string.Empty,
            // No date either: the sheet is printed to be filled and dated by the person holding it.
            IssueDateUtc: default,
            CalibrationDateUtc: default,
            DueDateUtc: null,
            ReceivingDateUtc: null,
            Procedure: template.DefaultProcedure,
            Place: department?.NameEn ?? department?.NameAr,
            TemperatureLimits: "23 ± 5 °C",
            HumidityLimits: "50 ± 30 %",
            Lab: lab,
            Customer: new FormParty(null, null, null, null),
            Device: new FormDevice(
                equipment.DeviceType,
                equipment.Label,
                equipment.SerialNumber,
                equipment.Range,
                equipment.Manufacture,
                equipment.ModelType,
                equipment.ResolutionValue,
                accuracyClass,
                "% FS",
                await TypeEnglishNameAsync(equipment.DeviceType, cancellationToken)),
            Standard: new FormStandard(
                standardRecord?.Description ?? standardRecord?.Name ?? department?.ReferenceStandardDescription,
                standardRecord?.ModelType ?? department?.ReferenceStandardType,
                standardRecord?.SerialNumber ?? department?.ReferenceStandardSerial,
                standardRecord?.Uncertainty ?? department?.ReferenceStandardUncertainty,
                standardRecord?.UncertaintyUnit ?? department?.ReferenceStandardUncertaintyUnit,
                standardRecord?.Resolution ?? department?.ReferenceStandardResolution,
                standardRecord?.CertificateDueAtUtc,
                standardRecord?.Range,
                standardRecord?.Accuracy,
                standardRecord?.AccuracyUnit),
            TemperatureC: null,
            HumidityPercent: null,
            TemperatureStartC: null,
            TemperatureEndC: null,
            ZeroBeforeM1: null,
            ZeroBeforeM2: null,
            ZeroAfterThirdRun: null,
            ReferenceZeroDeviation: null,
            Points: Array.Empty<FormPoint>(),
            Signatures: template.Signatures.OrderBy(s => s.Slot)
                .Select(s => new FormSignature(s.Slot, s.Role, s.Position, null))
                .ToList(),
            Tolerance: tolerance,
            AccuracyClassPercent: accuracyClass,
            Unit: equipment.Unit,
            PreviousCertificateNumber: null,
            PreviousCertificateDateUtc: null,
            VerificationUrl: null,
            VerificationCode: null,
            TraceabilityIncomplete: standardRecord is null
                && string.IsNullOrWhiteSpace(department?.ReferenceStandardName)
                && string.IsNullOrWhiteSpace(department?.ReferenceStandardDescription),
            DecisionPossible: true);
    }

    private async Task<FormParty> LabPartyAsync(CancellationToken cancellationToken)
    {
        var keys = new[]
        {
            Miyar.Application.Settings.LabProfileService.NameArKey,
            Miyar.Application.Settings.LabProfileService.NameEnKey,
            Miyar.Application.Settings.LabProfileService.AddressArKey,
            Miyar.Application.Settings.LabProfileService.AddressEnKey,
            Miyar.Application.Settings.LabProfileService.TelephonesKey,
            Miyar.Application.Settings.LabProfileService.FaxesKey
        };

        var values = await _db.AppSettings
            .AsNoTracking()
            .Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        string? Get(string key) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

        return new FormParty(
            Get(Miyar.Application.Settings.LabProfileService.NameEnKey)
            ?? Get(Miyar.Application.Settings.LabProfileService.NameArKey),
            Get(Miyar.Application.Settings.LabProfileService.AddressEnKey)
            ?? Get(Miyar.Application.Settings.LabProfileService.AddressArKey),
            Get(Miyar.Application.Settings.LabProfileService.TelephonesKey),
            Get(Miyar.Application.Settings.LabProfileService.FaxesKey));
    }

    /// <summary>
    /// The type's English name, which is what the certificate prints. The register names types in
    /// Arabic; this column is where the lab gives the same type its English words.
    /// </summary>
    private async Task<string?> TypeEnglishNameAsync(string? deviceType, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(deviceType))
        {
            return null;
        }

        var key = string.Join(' ', deviceType.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        var name = await _db.DeviceTypeSettings
            .AsNoTracking()
            .Where(s => s.Name == key)
            .Select(s => s.EnglishName)
            .FirstOrDefaultAsync(cancellationToken);

        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    private async Task<decimal?> TypePercentAsync(string? deviceType, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(deviceType))
        {
            return null;
        }

        var key = string.Join(' ', deviceType.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        return await _db.DeviceTypeSettings
            .AsNoTracking()
            .Where(s => s.Name == key)
            .Select(s => s.AcceptancePercentFs)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// The reference standard a certificate prints. Order: the job's own entry, then the device's
    /// override, then the lab's single standard. A null name means the lab has recorded nothing,
    /// and the paper says so rather than looking complete.
    /// </summary>
    private static (string? Name, string? Certificate, DateTime? DueAtUtc) ResolveStandard(
        Inspection inspection,
        Equipment? equipment)
    {
        if (!string.IsNullOrWhiteSpace(inspection.ReferenceStandardName))
        {
            return (inspection.ReferenceStandardName, inspection.ReferenceStandardCertificate, inspection.ReferenceStandardDueAtUtc);
        }

        if (!string.IsNullOrWhiteSpace(equipment?.ReferenceStandardName))
        {
            return (equipment!.ReferenceStandardName, equipment.ReferenceStandardCertificate, equipment.ReferenceStandardDueAtUtc);
        }

        var department = inspection.Department;
        return string.IsNullOrWhiteSpace(department?.ReferenceStandardName)
            ? (null, null, null)
            : (department!.ReferenceStandardName, department.ReferenceStandardCertificate, department.ReferenceStandardDueAtUtc);
    }

    /// <summary>The data a certificate is printed from, with the public verification link.</summary>
    public async Task<InspectionCertificateDto> GetCertificateAsync(int id, CancellationToken cancellationToken)
    {
        var inspection = await _db.Inspections
            .AsNoTracking()
            .Include(i => i.Equipment)
            .Include(i => i.Department)
            .Include(i => i.Readings)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (inspection is null || !CanSee(inspection.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.InspectionNotFound, id);
        }

        var equipment = inspection.Equipment!;
        var standard = ResolveStandard(inspection, equipment);

        return new InspectionCertificateDto(
            inspection.CertificateNumber,
            equipment.Label,
            equipment.SerialNumber,
            equipment.PartNumber,
            equipment.Range,
            equipment.Accuracy,
            inspection.Department?.NameAr ?? string.Empty,
            inspection.Department?.NameEn ?? string.Empty,
            inspection.InspectorName,
            inspection.InspectedAtUtc,
            inspection.Passed,
            inspection.ValidityDays,
            inspection.NextDueAtUtc,
            inspection.Notes,
            _links.BuildCertificateVerifyUrl(inspection.CertificateNumber, equipment.SerialNumber, inspection.InspectedAtUtc),
            // The code depends on the certificate and its date only: a device that is later removed
            // from the register must not turn a genuine sheet into "no such certificate".
            _links.CertificateVerifyCode(inspection.CertificateNumber, null, inspection.InspectedAtUtc),
            DateTime.UtcNow,
            standard.Name,
            standard.Certificate,
            standard.DueAtUtc,
            inspection.ProcedureRef,
            inspection.TemperatureC,
            inspection.HumidityPercent,
            inspection.UncertaintyValue,
            inspection.UncertaintyUnit,
            inspection.CoverageFactor,
            inspection.DecisionRule,
            inspection.ApprovedByName,
            inspection.ApprovedAtUtc,
            equipment.Unit,
            equipment.Workshop,
            inspection.Readings
                .OrderBy(r => r.Position)
                .Select(r => new CertificateReadingDto(
                    r.Position, r.Point, r.ReferenceValue, r.MeasuredValue, r.ErrorValue, r.Tolerance, r.Unit, r.Passed, r.AcceptancePercent))
                .ToList(),
            inspection.OverrideReason,
            string.IsNullOrWhiteSpace(standard.Name),
            inspection.Readings.Any(r => r.Tolerance is not null),
            Voided: inspection.VoidedAtUtc is not null,
            VoidedAtUtc: inspection.VoidedAtUtc,
            VoidedByName: inspection.VoidedByName,
            VoidReason: inspection.VoidReason);
    }

    /// <summary>
    /// Records an inspection. Everything a certificate needs is fixed here, at signing time:
    /// the inspector's name, the interval, the next due date and the certificate number.
    /// </summary>
    public async Task<InspectionDto> CreateAsync(CreateInspectionRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            throw new UnauthorizedException(MessageKeys.AuthInvalidCredentials);
        }

        var equipment = await _db.Equipment
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == request.EquipmentId, cancellationToken);

        // Where the acceptance figure comes from, in order: the device's own override, then the
        // percentage its type carries. A limit the technician typed wins over both.
        var typePercent = equipment?.AcceptancePercentFs
                          ?? await TypePercentAsync(equipment?.DeviceType, cancellationToken);

        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, request.EquipmentId);
        }

        // The form is a choice, not a default. A record with no form printed the accredited sheet -
        // EGAC header, accreditation footer and F/AD.P/11/03 - while the register showed no form at
        // all, so a lab that is not accredited could issue an accredited certificate without anyone
        // choosing one. The wizard asks for it, and the server refuses a job that arrives without it.
        var templateCode = Trim(request.CertificateTemplateCode);
        if (templateCode is null)
        {
            throw new ValidationException(MessageKeys.InspectionFormRequired);
        }

        if (!await _db.CertificateTemplates.AsNoTracking().AnyAsync(t => t.Code == templateCode, cancellationToken))
        {
            throw new ValidationException(MessageKeys.InspectionFormUnknown);
        }

        // A certificate must not issue with a blank LABORATORY DATA block. The block is the lab's
        // fixed identity, not something typed per certificate, so an empty one prints a sheet that
        // names no laboratory - and that sheet gets signed and filed. Refusing here says what is
        // missing; the blank page says nothing until an auditor asks.
        var labKeys = new[]
        {
            LabProfileService.NameArKey, LabProfileService.NameEnKey,
            LabProfileService.AddressArKey, LabProfileService.AddressEnKey
        };
        var lab = await _db.AppSettings.AsNoTracking()
            .Where(s => labKeys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        static bool Filled(Dictionary<string, string> values, params string[] keys) =>
            keys.Any(k => values.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v));

        if (!Filled(lab, LabProfileService.NameArKey, LabProfileService.NameEnKey)
            || !Filled(lab, LabProfileService.AddressArKey, LabProfileService.AddressEnKey))
        {
            throw new ValidationException(MessageKeys.CertificateLabBlockEmpty);
        }

        // The customer block is the department that owns the instrument, so a department with no
        // name is the only way it can come out blank. Refusing here keeps a nameless sheet off the
        // printer: the blank one gets signed and filed just the same, and nobody can say whose it is.
        if (string.IsNullOrWhiteSpace(equipment.Department?.NameAr)
            && string.IsNullOrWhiteSpace(equipment.Department?.NameEn))
        {
            throw new ValidationException(MessageKeys.CertificateCustomerMissing);
        }

        var now = DateTime.UtcNow;
        var inspectedAt = request.InspectedAtUtc?.ToUniversalTime() ?? now;

        // A little clock skew is fine; a future inspection is not: it would move a due date
        // forward without anyone having inspected anything.
        if (inspectedAt > now.AddHours(12) || inspectedAt < now.AddYears(-10))
        {
            throw new ValidationException(MessageKeys.InspectionDateInvalid);
        }

        var validityDays = request.ValidityDays ?? equipment.CalibrationIntervalDays;
        if (validityDays is < 1 or > MaxValidityDays)
        {
            throw new ValidationException(MessageKeys.InspectionValidityRange);
        }

        // A certificate must not contradict itself: a pass over a point outside its limit is
        // refused unless the technician records why, and the reason is printed on the paper.
        // A certificate carries a measurement. Without one it is a blank form with a number on it,
        // and the server refuses it whatever the screen allowed.
        var readings = request.Readings ?? Array.Empty<CreateReadingRequest>();
        var filled = readings.Where(r => r.ReferenceValue is not null && r.MeasuredValue is not null).ToList();
        if (filled.Count == 0)
        {
            throw new ValidationException(MessageKeys.InspectionNeedsReadings);
        }

        if (readings.Any(r => (r.ReferenceValue is null) != (r.MeasuredValue is null)))
        {
            throw new ValidationException(MessageKeys.InspectionIncompleteReading);
        }

        var outside = (request.Readings ?? Array.Empty<CreateReadingRequest>())
            .Where(r => r.Tolerance is not null && r.MeasuredValue is not null && r.ReferenceValue is not null)
            .Where(r => Math.Abs(r.MeasuredValue!.Value - r.ReferenceValue!.Value) > Math.Abs(r.Tolerance!.Value))
            .ToList();

        if (request.Passed && outside.Count > 0 && string.IsNullOrWhiteSpace(request.OverrideReason))
        {
            throw new ValidationException(MessageKeys.InspectionOverrideNeedsReason);
        }

        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        if (notes is { Length: > MaxNotesLength })
        {
            throw new ValidationException(MessageKeys.InspectionNotesTooLong);
        }

        var inspectorName = await _db.Users
            .Where(u => u.Id == _currentUser.UserId!.Value)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken) ?? _currentUser.Email ?? "—";

        // The register states its interval in months, so the due date is that many calendar months
        // from the calibration, keeping the day of the month. Months x 30 days made a 12-month
        // certificate come due five days early. An explicit validity in days still wins when the
        // technician types one.
        var intervalMonths = request.ValidityDays is null ? equipment.IntervalMonths : null;
        var nextDueAtUtc = intervalMonths is > 0
            ? inspectedAt.AddMonths(intervalMonths.Value)
            : inspectedAt.AddDays(validityDays);

        var inspection = new Inspection
        {
            EquipmentId = equipment.Id,
            DepartmentId = equipment.DepartmentId,
            // Who created the record is the audit trail, and it stays on the record whether or not a
            // name prints. The sheet's sign-off block is his own, with his captions and blank lines.
            InspectorUserId = _currentUser.UserId.Value,
            InspectorName = inspectorName,
            InspectedAtUtc = inspectedAt,
            Passed = request.Passed,
            // The stored interval is the one the sheet is printed from, so it agrees with the date.
            ValidityDays = (nextDueAtUtc - inspectedAt).Days,
            NextDueAtUtc = nextDueAtUtc,
            Notes = notes,
            DeviceWasOutOfService = equipment.IsOutOfService,
            CertificateNumber = await NextCertificateNumberAsync(inspectedAt, cancellationToken),
            ReferenceStandardName = Trim(request.ReferenceStandardName),
            ReferenceStandardCertificate = Trim(request.ReferenceStandardCertificate),
            ReferenceStandardDueAtUtc = request.ReferenceStandardDueAtUtc?.ToUniversalTime(),
            ProcedureRef = Trim(request.ProcedureRef),
            TemperatureC = request.TemperatureC,
            HumidityPercent = request.HumidityPercent,
            UncertaintyValue = request.UncertaintyValue,
            UncertaintyUnit = Trim(request.UncertaintyUnit),
            CoverageFactor = request.CoverageFactor,
            DecisionRule = Trim(request.DecisionRule) ?? BuildDecisionRule(request.Readings, equipment.Unit),
            ApprovedByName = Trim(request.ApprovedByName),
            ApprovedAtUtc = string.IsNullOrWhiteSpace(request.ApprovedByName) ? null : now,
            OverrideReason = Trim(request.OverrideReason),
            CertificateTemplateCode = templateCode,
            AccuracyClassAtIssue = typePercent,
            TemperatureStartC = request.TemperatureStartC,
            TemperatureEndC = request.TemperatureEndC,
            ZeroBeforeM1 = request.ZeroBeforeM1,
            ZeroBeforeM2 = request.ZeroBeforeM2,
            ZeroAfterThirdRun = request.ZeroAfterThirdRun,
            ReferenceZeroDeviation = request.ReferenceZeroDeviation,
            PreviousCertificateNumber = Trim(request.PreviousCertificateNumber),
            PreviousCertificateDateUtc = request.PreviousCertificateDateUtc?.ToUniversalTime(),
            PreviousInspectionId = request.PreviousInspectionId
        };

        // The points are the measurement, so they are written with the inspection, in order, with
        // the error computed once here: the printed error can then never drift from the readings.
        var position = 0;
        foreach (var reading in request.Readings ?? Array.Empty<CreateReadingRequest>())
        {
            if (string.IsNullOrWhiteSpace(reading.Point) && reading.MeasuredValue is null && reading.ReferenceValue is null)
            {
                continue;
            }

            position++;

            // Two runs make a mean and a hysteresis; one run makes a mean of one. The mean is what
            // the error is measured from, which is why the accredited sheet computes it first.
            decimal? mean = reading.MeasuredValue is null
                ? null
                : reading.MeasuredValue2 is null
                    ? reading.MeasuredValue
                    : Math.Round((reading.MeasuredValue.Value + reading.MeasuredValue2.Value) / 2m, 6);

            // The deviation is the standard's reading minus the UUT's reading, as his accredited
            // header defines it: dP = Miw - pe, with Miw the mean of the reference readings and pe
            // the UUT's indication. Where no standard reading was recorded the nominal point stands
            // in for it, which is the same figure when the standard was set to nominal.
            //
            // The field names are a trap for whoever reads this next: ReferenceValue holds the
            // NOMINAL point, StandardValue holds what the reference standard read, and
            // MeasuredValue/MeasuredValue2 hold the UUT's own runs.
            var referenceM1 = reading.StandardValue ?? reading.ReferenceValue;
            var referenceReading = referenceM1 is null || reading.StandardValue2 is null
                ? referenceM1
                : Math.Round((referenceM1.Value + reading.StandardValue2.Value) / 2m, 6);

            // His filled instance settles the sign: 10.014 against 10 prints -0.014, so the deviation
            // is the UUT's mean minus the reference. The reference in that subtraction is the
            // standard's reading, not the nominal point - on the test data the two coincide, which
            // is what kept that difference invisible.
            decimal? error = mean is not null && referenceReading is not null
                ? mean - referenceReading
                : null;

            decimal? hysteresis = reading.MeasuredValue is not null && reading.MeasuredValue2 is not null
                ? Math.Abs(reading.MeasuredValue.Value - reading.MeasuredValue2.Value)
                : null;

            // A limit nobody typed is computed from the acceptance percentage and the device's full
            // scale, and the percentage is recorded with the point so the paper can print its basis.
            var tolerance = reading.Tolerance;
            var acceptancePercent = reading.AcceptancePercent;
            if (tolerance is null && typePercent is > 0
                && equipment.RangeFrom is not null && equipment.RangeTo is not null
                && equipment.RangeTo - equipment.RangeFrom > 0)
            {
                tolerance = Math.Round(typePercent.Value / 100m * (equipment.RangeTo.Value - equipment.RangeFrom.Value), 6);
                acceptancePercent = typePercent;
            }

            bool? passed = reading.Passed ?? (error is not null && tolerance is not null
                ? Math.Abs(error.Value) <= Math.Abs(tolerance.Value)
                : null);

            inspection.Readings.Add(new InspectionReading
            {
                Position = position,
                Point = (reading.Point ?? string.Empty).Trim(),
                ReferenceValue = reading.ReferenceValue,
                MeasuredValue = reading.MeasuredValue,
                ErrorValue = error,
                Tolerance = tolerance,
                AcceptancePercent = tolerance is null ? null : acceptancePercent,
                MeasuredValue2 = reading.MeasuredValue2,
                StandardValue = reading.StandardValue,
                StandardValue2 = reading.StandardValue2,
                MeanValue = mean,
                HysteresisValue = hysteresis,
                Unit = Trim(reading.Unit) ?? equipment.Unit,
                Passed = passed
            });
        }

        // A sheet with no acceptance limit judges nothing, so it must not move the device either
        // way: no fresh twelve months, and no out-of-service either. The paper says no decision.
        var decisionPossible = inspection.Readings.Any(r => r.Tolerance is not null);

        if (!decisionPossible)
        {
            equipment.UpdatedAtUtc = now;
        }
        else if (request.Passed)
        {
            // A passed inspection is the calibration event: it clears the fault and sets the
            // next due date from the day of the inspection, not from today.
            equipment.IsOutOfService = false;
            equipment.ApplyCalibration(inspectedAt, validityDays);
        }
        else
        {
            // A failed inspection takes the device out of service. The due date is left alone:
            // the certificate records what was found, and the device waits for a pass.
            equipment.IsOutOfService = true;
            equipment.UpdatedAtUtc = now;
        }

        // Drift is this year's mean against last year's at the same point. The previous sheet may be
        // one of ours (linked) or one the lab holds on paper, in which case there is no drift to
        // compute and the column prints "—" rather than a made-up zero.
        if (request.PreviousInspectionId is not null)
        {
            var previous = await _db.InspectionReadings
                .AsNoTracking()
                .Where(r => r.InspectionId == request.PreviousInspectionId.Value)
                .ToListAsync(cancellationToken);

            foreach (var point in inspection.Readings)
            {
                var before = previous.FirstOrDefault(p => p.Position == point.Position);
                if (before?.MeanValue is not null && point.MeanValue is not null)
                {
                    point.DriftValue = point.MeanValue - before.MeanValue;
                }
            }
        }

        // The budget: each component is divided by its divisor (normal 2, rectangular √3) and the
        // combined uncertainty is their root sum square; the expanded one is K times that. Only the
        // components the lab has data for are stored - the rest stay null and print "—", because a
        // zero would claim there is no uncertainty there.
        var budget = await BuildBudgetAsync(equipment, request, inspection, cancellationToken);
        foreach (var point in inspection.Readings)
        {
            point.UncertaintyStd = budget.Std;
            point.UncertaintyStdDrift = budget.StdDrift;
            point.UncertaintyTemperature = budget.Temperature;
            point.UncertaintyStdError = budget.StdError;
            point.UncertaintyStdResolution = budget.StdResolution;
            point.UncertaintyZeroDeviation = inspection.ZeroBeforeM1;
            point.UncertaintyHysteresis = point.HysteresisValue;
            point.UncertaintyUutResolution = budget.UutResolution;
            point.UncertaintyHead = budget.Head;

            var parts = new[]
            {
                Divide(budget.Std, 2m), Divide(budget.StdDrift, (decimal)Math.Sqrt(3)),
                Divide(budget.Temperature, (decimal)Math.Sqrt(3)), Divide(budget.StdError, 2m),
                Divide(budget.StdResolution, (decimal)Math.Sqrt(3)), Divide(inspection.ZeroBeforeM1, (decimal)Math.Sqrt(3)),
                Divide(point.HysteresisValue, (decimal)Math.Sqrt(3)), Divide(budget.UutResolution, (decimal)Math.Sqrt(3)),
                Divide(budget.Head, (decimal)Math.Sqrt(3))
            };

            // A combined uncertainty is only stated when every component was evaluated. A budget
            // with a hole in it produces an understated total, and that total is the one number an
            // assessor recomputes by hand - so a missing component means no total at all, never a
            // zero and never a partial sum.
            var allEvaluated = parts.All(v => v is not null);
            if (allEvaluated)
            {
                var combined = (decimal)Math.Sqrt((double)parts.Sum(v => v!.Value * v.Value));
                point.UncertaintyCombined = Math.Round(combined, 6);
                point.UncertaintyExpanded = Math.Round(combined * (request.CoverageFactor ?? 2m), 6);
            }
        }

        // Signatures are recorded per job: the form says which slots exist, the job says who signed.
        foreach (var signature in request.Signatures ?? Array.Empty<CreateSignatureRequest>())
        {
            inspection.Signatures.Add(new InspectionSignature
            {
                Slot = signature.Slot,
                Role = Trim(signature.Role) ?? string.Empty,
                Position = Trim(signature.Position),
                Name = Trim(signature.Name)
            });
        }

        _db.Inspections.Add(inspection);

        // Two inspectors can save at the same moment and compute the same next number. The
        // unique index rejects the loser; it takes the next free number and saves again
        // rather than showing the inspector an error about something they did not do.
        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                break;
            }
            catch (DbUpdateException) when (attempt < maxAttempts)
            {
                var taken = await _db.Inspections
                    .AsNoTracking()
                    .AnyAsync(i => i.CertificateNumber == inspection.CertificateNumber, cancellationToken);

                if (!taken)
                {
                    throw;
                }

                inspection.CertificateNumber = await NextCertificateNumberAsync(inspectedAt, cancellationToken);
            }
        }

        // The certificate is captured now, from the very data the renderer would read, so a reprint
        // years later is the same document even if the template, the device or the lab's standard
        // has moved on. A failure here must not lose the job: the certificate still prints, from
        // the live data, and the next save tries again.
        try
        {
            var form = await GetFormDataAsync(inspection.Id, cancellationToken);
            inspection.PrintSnapshotJson = System.Text.Json.JsonSerializer.Serialize(form);
            inspection.PrintSnapshotAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception)
        {
            // Left without a snapshot on purpose: the paper is still printable, and the missing
            // capture is visible in the database rather than hidden behind a half-written one.
        }

        return ToDto(inspection, equipment, DateTime.UtcNow);
    }

    /// <summary>
    /// MIYAR-2026-000042. The sequence is per year and is read from the rows themselves, so a
    /// restored backup keeps counting from where it was. The unique index on the number is the
    /// real guard: a collision is retried instead of being silently accepted.
    /// </summary>
    private async Task<string> NextCertificateNumberAsync(DateTime inspectedAt, CancellationToken cancellationToken)
    {
        var year = inspectedAt.Year;
        var prefix = $"MIYAR-{year}-";

        var lastNumber = await _db.Inspections
            .Where(i => i.CertificateNumber.StartsWith(prefix))
            .OrderByDescending(i => i.CertificateNumber)
            .Select(i => i.CertificateNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var next = 1;
        if (lastNumber is not null && int.TryParse(lastNumber[prefix.Length..], out var last))
        {
            next = last + 1;
        }

        return $"{prefix}{next:D6}";
    }

    public async Task<InspectionStatsDto> GetStatsAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var from = now.AddDays(-30);

        // Cancelled certificates are not activity: they never happened as far as the counts go.
        var rows = _db.Inspections.AsNoTracking().Where(i => i.VoidedAtUtc == null).AsQueryable();
        if (!_currentUser.IsAdmin)
        {
            var departmentId = _currentUser.DepartmentId
                ?? throw new ForbiddenException(MessageKeys.AuthNoDepartment);
            rows = rows.Where(i => i.DepartmentId == departmentId);
        }

        var last30 = rows.Where(i => i.InspectedAtUtc >= from);
        var passed = await last30.CountAsync(i => i.Passed, cancellationToken);
        var failed = await last30.CountAsync(i => !i.Passed, cancellationToken);

        return new InspectionStatsDto(
            Last30Days: passed + failed,
            PassedLast30Days: passed,
            FailedLast30Days: failed,
            DevicesInspectedThisYear: await rows.CountAsync(i => i.InspectedAtUtc.Year == now.Year, cancellationToken));
    }

    /// <summary>
    /// Whole days between the lab's today and a due date, counted on dates rather than on the clock:
    /// a 360-day certificate issued at noon was reading 359 the same afternoon.
    /// </summary>
    private static int DaysBetween(DateTime fromUtc, DateTime toUtc) =>
        (int)Math.Floor((Miyar.Application.Common.LabClock.Local(toUtc).Date
                         - Miyar.Application.Common.LabClock.Local(fromUtc).Date).TotalDays);

    private bool CanSee(int departmentId) =>
        _currentUser.IsAdmin || _currentUser.DepartmentId == departmentId;

    private static InspectionDto ToDto(Inspection inspection, DateTime now) =>
        ToDto(inspection, inspection.Equipment!, now);

    private static InspectionDto ToDto(Inspection inspection, Equipment equipment, DateTime now) =>
        new(
            inspection.Id,
            inspection.EquipmentId,
            equipment.Label,
            equipment.SerialNumber,
            equipment.Range,
            equipment.Accuracy,
            inspection.DepartmentId,
            inspection.Department?.NameAr ?? string.Empty,
            inspection.Department?.NameEn ?? string.Empty,
            inspection.InspectorName,
            inspection.InspectedAtUtc,
            inspection.Passed,
            inspection.ValidityDays,
            inspection.NextDueAtUtc,
            inspection.Notes,
            inspection.CertificateNumber,
            inspection.DeviceWasOutOfService,
            equipment.NextDueAtUtc == inspection.NextDueAtUtc,
            DaysBetween(Miyar.Application.Common.LabClock.StartOfTodayUtc(now), inspection.NextDueAtUtc),
            IsVoided: inspection.VoidedAtUtc is not null,
            VoidedAtUtc: inspection.VoidedAtUtc,
            VoidedByName: inspection.VoidedByName,
            VoidReason: inspection.VoidReason);

    /// <summary>Empty text is stored as nothing, so a certificate never prints a blank field.</summary>
    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// The rule the verdict was reached by, in words, taken from the limits actually applied at the
    /// points rather than from a number typed once: an auditor checks the rule against the table.
    /// </summary>
    private static string? BuildDecisionRule(IReadOnlyList<CreateReadingRequest>? readings, string? unit)
    {
        var limits = (readings ?? Array.Empty<CreateReadingRequest>())
            .Where(r => r.Tolerance is not null)
            .Select(r => Math.Abs(r.Tolerance!.Value))
            .Distinct()
            .ToList();

        if (limits.Count == 0)
        {
            return null;
        }

        var stated = string.Join(" / ", limits.Select(l => "\u2066" + l.ToString("0.###") + "\u2069"));
        var unitText = string.IsNullOrWhiteSpace(unit) ? string.Empty : $" {unit}";

        return limits.Count == 1
            ? $"قاعدة بسيطة: يُقبل الجهاز إذا كان الخطأ داخل حد القبول ±{stated}{unitText} عند كل نقطة."
            : $"قاعدة بسيطة: يُقبل الجهاز إذا كان الخطأ داخل حد القبول عند كل نقطة (±{stated}{unitText}).";
    }
}
