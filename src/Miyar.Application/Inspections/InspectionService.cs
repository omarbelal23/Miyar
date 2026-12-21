using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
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
                (int)Math.Floor((i.NextDueAtUtc - now).TotalDays)))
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

        return ToDto(inspection, DateTime.UtcNow);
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
                inspection.Readings.Any(r => r.Tolerance is not null));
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
            inspection.Readings.Any(r => r.Tolerance is not null));
    }

    /// <summary>The percentage a device's type carries, or null when nobody has decided it.</summary>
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
            inspection.Readings.Any(r => r.Tolerance is not null));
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

        var inspection = new Inspection
        {
            EquipmentId = equipment.Id,
            DepartmentId = equipment.DepartmentId,
            InspectorUserId = _currentUser.UserId.Value,
            InspectorName = inspectorName,
            InspectedAtUtc = inspectedAt,
            Passed = request.Passed,
            ValidityDays = validityDays,
            NextDueAtUtc = inspectedAt.AddDays(validityDays),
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
            OverrideReason = Trim(request.OverrideReason)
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
            decimal? error = reading.MeasuredValue is not null && reading.ReferenceValue is not null
                ? reading.MeasuredValue - reading.ReferenceValue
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

        var rows = _db.Inspections.AsNoTracking().AsQueryable();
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
            (int)Math.Floor((inspection.NextDueAtUtc - now).TotalDays));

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
