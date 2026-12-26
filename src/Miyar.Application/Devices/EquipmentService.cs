using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Certificates;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;
using Miyar.Domain.Enums;

namespace Miyar.Application.Devices;

/// <summary>
/// Equipment is the core aggregate. Every read is scoped by department through
/// QueryExtensions.VisibleTo, and every write checks the same rule.
/// </summary>
public class EquipmentService
{
    private const long MaxImageBytes = 5 * 1024 * 1024;

    private static readonly string[] AllowedImageTypes =
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IQrCodeService _qrCodeService;
    private readonly IFileStorage _fileStorage;
    private readonly IAppLinkBuilder _linkBuilder;

    public EquipmentService(
        IApplicationDbContext db,
        ICurrentUser currentUser,
        IQrCodeService qrCodeService,
        IFileStorage fileStorage,
        IAppLinkBuilder linkBuilder)
    {
        _db = db;
        _currentUser = currentUser;
        _qrCodeService = qrCodeService;
        _fileStorage = fileStorage;
        _linkBuilder = linkBuilder;
    }

    public async Task<PagedResult<EquipmentDto>> ListAsync(EquipmentQuery query, CancellationToken cancellationToken)
    {
        // The lab's day, so a device due today is due here exactly as it is on the dashboard.
        var now = LabClock.StartOfTodayUtc(DateTime.UtcNow);
        var dbQuery = _db.Equipment.AsNoTracking().VisibleTo(_currentUser);

        // Archived devices are out of the working register by default. They are still there,
        // with their history, and an administrator can ask for them.
        if (!query.IncludeArchived)
        {
            dbQuery = dbQuery.Where(e => !e.IsArchived);
        }

        if (query.DepartmentId is not null && _currentUser.IsAdmin)
        {
            dbQuery = dbQuery.Where(e => e.DepartmentId == query.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            dbQuery = dbQuery.Where(e =>
                e.Label.Contains(term) ||
                e.SerialNumber.Contains(term) ||
                e.PartNumber.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.State))
        {
            if (!Enum.TryParse<CalibrationState>(query.State, ignoreCase: true, out var state))
            {
                throw new ValidationException(MessageKeys.EquipmentStateInvalid);
            }

            var dueSoonLimit = now.AddDays(Equipment.DueSoonWindowDays);
            dbQuery = state switch
            {
                CalibrationState.OutOfService => dbQuery.Where(e => e.IsOutOfService),
                // A device the plan gives a due date and nobody has ever calibrated is the most
                // overdue thing in the lab, not an exclusion. Requiring a past calibration here hid
                // all 444 of them: the plan dates them, the register has no record, and the queue
                // that exists to show that said nothing at all.
                CalibrationState.Overdue => dbQuery.Where(e => !e.IsOutOfService && e.NextDueAtUtc != null && e.NextDueAtUtc < now),
                CalibrationState.DueSoon => dbQuery.Where(e => !e.IsOutOfService && e.NextDueAtUtc != null && e.NextDueAtUtc > now && e.NextDueAtUtc <= dueSoonLimit),
                CalibrationState.NotRecorded => dbQuery.Where(e => !e.IsOutOfService && e.LastCalibratedAtUtc == null),
                _ => dbQuery.Where(e => !e.IsOutOfService && (e.NextDueAtUtc == null || e.NextDueAtUtc > dueSoonLimit))
            };
        }

        var total = await dbQuery.CountAsync(cancellationToken);

        var rows = await dbQuery
            .OrderBy(e => e.Department!.Code)
            .ThenBy(e => e.Label)
            .Page(query.Page, query.PageSize)
            .Select(e => new
            {
                Entity = e,
                DepartmentNameAr = e.Department!.NameAr,
                DepartmentNameEn = e.Department!.NameEn
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => ToDto(r.Entity, r.DepartmentNameAr, r.DepartmentNameEn, now))
            .ToList();

        return new PagedResult<EquipmentDto>(
            items,
            query.Page < 1 ? 1 : query.Page,
            query.PageSize is < 1 or > 200 ? 20 : query.PageSize,
            total);
    }

    /// <summary>
    /// One device's record, ready to print: the old system's البيانات الأساسية fields, the lab that
    /// issues the sheet, and its accreditation number when a template carries one.
    /// </summary>
    public async Task<DeviceRecordData> GetRecordAsync(int id, CancellationToken cancellationToken)
    {
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, id);
        }

        var labKeys = new[]
        {
            Miyar.Application.Settings.LabProfileService.NameArKey,
            Miyar.Application.Settings.LabProfileService.NameEnKey,
            Miyar.Application.Settings.LabProfileService.AddressArKey,
            Miyar.Application.Settings.LabProfileService.AddressEnKey,
            Miyar.Application.Settings.LabProfileService.TelephonesKey,
            Miyar.Application.Settings.LabProfileService.FaxesKey
        };

        var lab = await _db.AppSettings
            .AsNoTracking()
            .Where(s => labKeys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        string? Lab(string key) => lab.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

        // The number the letterhead carries: the accredited form's own accreditation, which is the
        // lab's, not the device's.
        var accreditation = await _db.CertificateTemplates
            .AsNoTracking()
            .Where(t => t.Code == "F/AD.P/11/03")
            .Select(t => t.AccreditationNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return new DeviceRecordData(
            equipment.Label,
            equipment.DeviceCode,
            equipment.ClassificationCode,
            equipment.DeviceType,
            equipment.ActivityCode,
            equipment.RankCode,
            equipment.CentreCode,
            equipment.ResponsibleName,
            equipment.ResponsibleRegisterNumber,
            equipment.CalibrationLocation,
            equipment.CalibrationWeek,
            equipment.CalibrationYear,
            equipment.LastCalibrationDate,
            equipment.CalibrationLocation2,
            equipment.CalibrationWeek2,
            equipment.CalibrationYear2,
            equipment.LastCalibrationDate2,
            equipment.LastReportDate,
            equipment.SupplierName,
            equipment.ItemName,
            equipment.ModelType,
            equipment.PartNumber,
            equipment.SerialNumber,
            equipment.Range,
            equipment.Accuracy,
            equipment.AcceptanceCriteria,
            equipment.PurchaseDate,
            equipment.ServiceStartDate,
            equipment.RepairCode,
            equipment.RepairState,
            equipment.CalibratingEngineer,
            equipment.Notes,
            equipment.Workshop,
            equipment.Department?.NameAr ?? string.Empty,
            equipment.Department?.NameEn,
            Lab(Miyar.Application.Settings.LabProfileService.NameArKey),
            Lab(Miyar.Application.Settings.LabProfileService.NameEnKey),
            Lab(Miyar.Application.Settings.LabProfileService.AddressArKey),
            Lab(Miyar.Application.Settings.LabProfileService.AddressEnKey),
            Lab(Miyar.Application.Settings.LabProfileService.TelephonesKey),
            Lab(Miyar.Application.Settings.LabProfileService.FaxesKey),
            accreditation,
            DateTime.UtcNow);
    }

    public async Task<EquipmentDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var now = LabClock.StartOfTodayUtc(DateTime.UtcNow);
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, id);
        }

        var dto = ToDto(equipment, equipment.Department?.NameAr ?? string.Empty, equipment.Department?.NameEn ?? string.Empty, now);

        // The device screen offers the same page the certificate's QR points at, so a person
        // standing in front of a customer can prove the sheet without the paper in hand.
        var certificate = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.EquipmentId == equipment.Id && i.CertificateNumber != string.Empty)
            .OrderByDescending(i => i.InspectedAtUtc)
            .Select(i => new { i.CertificateNumber, i.InspectedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        return certificate is null
            ? dto
            : dto with
            {
                CurrentCertificateNumber = certificate.CertificateNumber,
                CurrentCertificateVerifyUrl = _linkBuilder.BuildCertificateVerifyUrl(
                    certificate.CertificateNumber,
                    equipment.SerialNumber,
                    certificate.InspectedAtUtc)
            };
    }

    /// <summary>The QR code carries an opaque token, never the database id.</summary>
    public async Task<EquipmentDto> GetByQrTokenAsync(string qrToken, CancellationToken cancellationToken)
    {
        var now = LabClock.StartOfTodayUtc(DateTime.UtcNow);
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.QrToken == qrToken, cancellationToken);

        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, qrToken);
        }

        return ToDto(equipment, equipment.Department?.NameAr ?? string.Empty, equipment.Department?.NameEn ?? string.Empty, now);
    }

    /// <summary>
    /// The public card behind a QR code. It is deliberately not scoped by department: the code is
    /// printed on the device and anyone holding the device can scan it. It exposes only what is
    /// written on the device plus its calibration state, never accounts or history.
    /// </summary>
    public async Task<PublicEquipmentCardDto> GetPublicCardAsync(string qrToken, CancellationToken cancellationToken)
    {
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.QrToken == qrToken, cancellationToken)
            ?? throw new NotFoundException(MessageKeys.EquipmentNotFound, qrToken);

        var labels = Messages.StateLabels(equipment.StateAt(DateTime.UtcNow));

        var certificate = await _db.Inspections
            .AsNoTracking()
            .Where(i => i.EquipmentId == equipment.Id && i.CertificateNumber != string.Empty)
            .OrderByDescending(i => i.InspectedAtUtc)
            .Select(i => new { i.CertificateNumber, i.InspectedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        return new PublicEquipmentCardDto(
            equipment.Label,
            equipment.PartNumber,
            equipment.SerialNumber,
            equipment.Range,
            equipment.Accuracy,
            equipment.Department?.NameAr ?? string.Empty,
            equipment.Department?.NameEn ?? string.Empty,
            labels.Ar,
            labels.En,
            equipment.LastCalibratedAtUtc,
            equipment.NextDueAtUtc,
            certificate?.CertificateNumber,
            certificate?.InspectedAtUtc,
            certificate is null
                ? null
                : _linkBuilder.BuildCertificateVerifyUrl(
                    certificate.CertificateNumber,
                    equipment.SerialNumber,
                    certificate.InspectedAtUtc));
    }

    /// <summary>
    /// The QR token of one device, so the landing page can link to a real card instead of an example.
    /// Null when the database has no equipment yet.
    /// </summary>
    public async Task<string?> GetSampleQrTokenAsync(CancellationToken cancellationToken) =>
        await _db.Equipment.AsNoTracking()
            .OrderBy(e => e.Id)
            .Select(e => e.QrToken)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<QrPayloadDto> GetQrPayloadAsync(int id, CancellationToken cancellationToken)
    {
        var equipment = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, id);
        }

        return new QrPayloadDto(equipment.Id, equipment.Label, equipment.QrToken, _linkBuilder.BuildEquipmentScanUrl(equipment.QrToken));
    }

    public async Task<byte[]> GetQrPngAsync(int id, CancellationToken cancellationToken)
    {
        var payload = await GetQrPayloadAsync(id, cancellationToken);
        return _qrCodeService.CreatePng(payload.ScanUrl);
    }


    /// <summary>
    /// Copies the البيانات الأساسية fields from a request onto the device. One place, because the
    /// create form and the edit form carry the same record and must not drift apart: a field the
    /// form sends and this method forgets is a field that silently does nothing.
    /// </summary>
    private static void ApplyRecord(Equipment equipment, CreateEquipmentRequest request)
    {
        equipment.DeviceCode = Trim(request.DeviceCode) ?? equipment.DeviceCode;
        equipment.ClassificationCode = Trim(request.ClassificationCode);
        equipment.ActivityCode = Trim(request.ActivityCode);
        equipment.RankCode = Trim(request.RankCode);
        equipment.CentreCode = Trim(request.CentreCode);
        equipment.ResponsibleName = Trim(request.ResponsibleName);
        equipment.ResponsibleRegisterNumber = Trim(request.ResponsibleRegisterNumber);
        equipment.CalibrationLocation = Trim(request.CalibrationLocation);
        equipment.CalibrationLocation2 = Trim(request.CalibrationLocation2);
        equipment.CalibrationWeek = request.CalibrationWeek;
        equipment.CalibrationYear = request.CalibrationYear;
        equipment.CalibrationWeek2 = request.CalibrationWeek2;
        equipment.CalibrationYear2 = request.CalibrationYear2;
        equipment.LastCalibrationDate = request.LastCalibrationDate?.ToUniversalTime();
        equipment.LastCalibrationDate2 = request.LastCalibrationDate2?.ToUniversalTime();
        equipment.LastReportDate = request.LastReportDate?.ToUniversalTime();
        equipment.PurchaseDate = request.PurchaseDate?.ToUniversalTime();
        equipment.ServiceStartDate = request.ServiceStartDate?.ToUniversalTime();
        equipment.RepairCode = Trim(request.RepairCode);
        equipment.RepairState = Trim(request.RepairState);
        equipment.CalibratingEngineer = Trim(request.CalibratingEngineer);
        equipment.SupplierName = Trim(request.SupplierName);
        equipment.ItemName = Trim(request.ItemName);
        equipment.Notes = Trim(request.Notes);
        equipment.Workshop = Trim(request.Workshop);
        equipment.AcceptanceCriteria = Trim(request.AcceptanceCriteria);
    }

    private static void ApplyRecord(Equipment equipment, UpdateEquipmentRequest request)
    {
        equipment.DeviceCode = Trim(request.DeviceCode) ?? equipment.DeviceCode;
        equipment.ClassificationCode = Trim(request.ClassificationCode);
        equipment.ActivityCode = Trim(request.ActivityCode);
        equipment.RankCode = Trim(request.RankCode);
        equipment.CentreCode = Trim(request.CentreCode);
        equipment.ResponsibleName = Trim(request.ResponsibleName);
        equipment.ResponsibleRegisterNumber = Trim(request.ResponsibleRegisterNumber);
        equipment.CalibrationLocation = Trim(request.CalibrationLocation);
        equipment.CalibrationLocation2 = Trim(request.CalibrationLocation2);
        equipment.CalibrationWeek = request.CalibrationWeek;
        equipment.CalibrationYear = request.CalibrationYear;
        equipment.CalibrationWeek2 = request.CalibrationWeek2;
        equipment.CalibrationYear2 = request.CalibrationYear2;
        equipment.LastCalibrationDate = request.LastCalibrationDate?.ToUniversalTime();
        equipment.LastCalibrationDate2 = request.LastCalibrationDate2?.ToUniversalTime();
        equipment.LastReportDate = request.LastReportDate?.ToUniversalTime();
        equipment.PurchaseDate = request.PurchaseDate?.ToUniversalTime();
        equipment.ServiceStartDate = request.ServiceStartDate?.ToUniversalTime();
        equipment.RepairCode = Trim(request.RepairCode);
        equipment.RepairState = Trim(request.RepairState);
        equipment.CalibratingEngineer = Trim(request.CalibratingEngineer);
        equipment.SupplierName = Trim(request.SupplierName);
        equipment.ItemName = Trim(request.ItemName);
        equipment.Notes = Trim(request.Notes);
        equipment.Workshop = Trim(request.Workshop);
        equipment.AcceptanceCriteria = Trim(request.AcceptanceCriteria);
    }

    public async Task<EquipmentDto> CreateAsync(CreateEquipmentRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Label, request.PartNumber, request.SerialNumber, request.Range, request.Accuracy, request.CalibrationIntervalDays);

        var departmentId = await ResolveDepartmentAsync(request.DepartmentId, cancellationToken);
        var label = request.Label.Trim().ToUpperInvariant();

        await EnsureUniqueAsync(label, Trim(request.SerialNumber), null, cancellationToken);

        var equipment = new Equipment
        {
            Label = label,
            PartNumber = Trim(request.PartNumber),
            SerialNumber = Trim(request.SerialNumber),
            Range = request.Range.Trim(),
            Accuracy = request.Accuracy.Trim(),
            DepartmentId = departmentId,
            CalibrationIntervalDays = request.CalibrationIntervalDays,
            // The type is what lets the device inherit its acceptance percentage; a device added by
            // hand without it can never pick one up. The rest are what his forms print under the
            // device's name, and typing them here is cheaper than editing the row afterwards.
            DeviceType = Trim(request.DeviceType),
            ModelType = Trim(request.ModelType),
            Manufacture = Trim(request.Manufacture),
            ResolutionValue = Trim(request.Resolution),
            RangeFrom = ParseRangeEnds(request.Range).From,
            RangeTo = ParseRangeEnds(request.Range).To,
            QrToken = Guid.NewGuid().ToString("N")
        };

        ApplyRecord(equipment, request);

        if (request.LastCalibratedAtUtc is not null)
        {
            equipment.ApplyCalibration(request.LastCalibratedAtUtc.Value, request.CalibrationIntervalDays, equipment.IntervalMonths);
        }

        _db.Equipment.Add(equipment);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(equipment.Id, cancellationToken);
    }

    public async Task<EquipmentDto> UpdateAsync(int id, UpdateEquipmentRequest request, CancellationToken cancellationToken)
    {
        Validate(request.Label, request.PartNumber, request.SerialNumber, request.Range, request.Accuracy, request.CalibrationIntervalDays);

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, id);
        }

        // The editor sends the version it read. If the row has moved on since then, this edit
        // is refused rather than overwriting whatever was saved in between.
        if (request.Version is not null && request.Version != equipment.Version)
        {
            throw new ConflictException(MessageKeys.EquipmentModifiedBySomeoneElse);
        }

        var label = request.Label.Trim().ToUpperInvariant();
        await EnsureUniqueAsync(label, Trim(request.SerialNumber), id, cancellationToken);

        equipment.Label = label;
        equipment.PartNumber = Trim(request.PartNumber);
        equipment.SerialNumber = Trim(request.SerialNumber);
        equipment.Range = request.Range.Trim();
        equipment.Accuracy = request.Accuracy.Trim();
        equipment.DeviceType = Trim(request.DeviceType);
        equipment.ModelType = Trim(request.ModelType);
        equipment.Manufacture = Trim(request.Manufacture);
        equipment.ResolutionValue = Trim(request.Resolution);
        ApplyRecord(equipment, request);
        var ends = ParseRangeEnds(equipment.Range);
        equipment.RangeFrom = ends.From ?? equipment.RangeFrom;
        equipment.RangeTo = ends.To ?? equipment.RangeTo;

        if (equipment.CalibrationIntervalDays != request.CalibrationIntervalDays ||
            equipment.LastCalibratedAtUtc != request.LastCalibratedAtUtc)
        {
            if (request.LastCalibratedAtUtc is null)
            {
                equipment.CalibrationIntervalDays = request.CalibrationIntervalDays;
                equipment.NextDueAtUtc = null;
            }
            else
            {
                equipment.ApplyCalibration(request.LastCalibratedAtUtc.Value, request.CalibrationIntervalDays, equipment.IntervalMonths);
            }
        }

        // Empty means "use the lab's standard", which is what almost every device wants.
        equipment.ReferenceStandardName = string.IsNullOrWhiteSpace(request.ReferenceStandardName)
            ? null
            : request.ReferenceStandardName.Trim();
        equipment.ReferenceStandardCertificate = string.IsNullOrWhiteSpace(request.ReferenceStandardCertificate)
            ? null
            : request.ReferenceStandardCertificate.Trim();
        equipment.ReferenceStandardDueAtUtc = request.ReferenceStandardDueAtUtc?.ToUniversalTime();
        equipment.AcceptancePercentFs = request.AcceptancePercentFs is > 0 and <= 100
            ? request.AcceptancePercentFs
            : null;

        equipment.UpdatedAtUtc = DateTime.UtcNow;
        equipment.Version++;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else saved this device between the read and this write. Their edit is
            // kept and this one is refused, rather than quietly replacing what they wrote.
            throw new ConflictException(MessageKeys.EquipmentModifiedBySomeoneElse);
        }

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Takes a device out of the working register without touching its record. Reversible.
    /// </summary>
    public async Task<EquipmentDto> ArchiveAsync(int id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.EquipmentArchiveAdminOnly);
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                        ?? throw new NotFoundException(MessageKeys.EquipmentNotFound, id);

        equipment.IsArchived = true;
        equipment.UpdatedAtUtc = DateTime.UtcNow;
        equipment.Version++;
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Puts an archived device back into the working register.</summary>
    public async Task<EquipmentDto> RestoreAsync(int id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.EquipmentArchiveAdminOnly);
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                        ?? throw new NotFoundException(MessageKeys.EquipmentNotFound, id);

        equipment.IsArchived = false;
        equipment.UpdatedAtUtc = DateTime.UtcNow;
        equipment.Version++;
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.EquipmentDeleteAdminOnly);
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                        ?? throw new NotFoundException(MessageKeys.EquipmentNotFound, id);

        // A device that has ever been inspected or reported faulty carries records a client may
        // quote years later. It is retired (out of service), never deleted.
        var hasRecords =
            await _db.Inspections.AnyAsync(i => i.EquipmentId == id, cancellationToken) ||
            await _db.FaultReports.AnyAsync(f => f.EquipmentId == id, cancellationToken);

        if (hasRecords)
        {
            throw new ValidationException(MessageKeys.EquipmentDeleteHasRecords);
        }

        _db.Equipment.Remove(equipment);
        await _db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(equipment.ImagePath))
        {
            await _fileStorage.DeleteAsync(equipment.ImagePath, cancellationToken);
        }
    }

    public async Task<EquipmentDto> UploadImageAsync(int id, Stream content, string fileName, string contentType, long length, CancellationToken cancellationToken)
    {
        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (equipment is null || !CanSee(equipment.DepartmentId))
        {
            throw new NotFoundException(MessageKeys.EquipmentNotFound, id);
        }

        if (length <= 0 || length > MaxImageBytes)
        {
            throw new ValidationException(MessageKeys.EquipmentImageSize);
        }

        if (!AllowedImageTypes.Contains(contentType?.ToLowerInvariant()))
        {
            throw new ValidationException(MessageKeys.EquipmentImageType);
        }

        var previous = equipment.ImagePath;
        equipment.ImagePath = await _fileStorage.SaveAsync(content, fileName, contentType!, cancellationToken);
        equipment.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(previous))
        {
            await _fileStorage.DeleteAsync(previous, cancellationToken);
        }

        return await GetAsync(id, cancellationToken);
    }

    private bool CanSee(int departmentId) =>
        _currentUser.IsAdmin || _currentUser.DepartmentId == departmentId;

    private async Task<int> ResolveDepartmentAsync(int? requestedDepartmentId, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            // A normal user cannot file a device into another department, even by sending its id.
            var own = _currentUser.DepartmentId
                      ?? throw new ForbiddenException(MessageKeys.EquipmentNoDepartment);

            if (requestedDepartmentId is not null && requestedDepartmentId != own)
            {
                throw new ForbiddenException(MessageKeys.EquipmentOtherDepartment);
            }

            return own;
        }

        if (requestedDepartmentId is null)
        {
            throw new ValidationException(MessageKeys.EquipmentDepartmentRequired);
        }

        var exists = await _db.Departments.AnyAsync(d => d.Id == requestedDepartmentId && d.IsActive, cancellationToken);
        if (!exists)
        {
            throw new ValidationException(MessageKeys.EquipmentDepartmentMissing, requestedDepartmentId);
        }

        return requestedDepartmentId.Value;
    }

    /// <summary>Blank register fields stay null instead of becoming an empty string that looks like data.</summary>
    /// <summary>
    /// The numeric ends of a range written the way the register writes it, "0 : 40 MPa". The
    /// acceptance percentage is a share of full scale, so a device whose ends are not read has no
    /// computable tolerance however its type is set - which is exactly what a device typed in by
    /// hand used to hit.
    /// </summary>
    private static (decimal? From, decimal? To) ParseRangeEnds(string? range)
    {
        if (string.IsNullOrWhiteSpace(range))
        {
            return (null, null);
        }

        var parts = range.Replace('–', '-').Replace('—', '-')
            .Split(new[] { ':', '-' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            return (null, null);
        }

        static decimal? Number(string text)
        {
            var digits = new string(text.TakeWhile(ch => char.IsDigit(ch) || ch is '.' or ',' or '+' or '-').ToArray())
                .Replace(',', '.');
            return decimal.TryParse(digits, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;
        }

        var from = Number(parts[0]);
        var to = Number(parts[1]);
        return (from, to);
    }

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task EnsureUniqueAsync(string label, string? serialNumber, int? exceptId, CancellationToken cancellationToken)
    {
        var labelTaken = await _db.Equipment.AnyAsync(
            e => e.Label == label && (exceptId == null || e.Id != exceptId), cancellationToken);

        if (labelTaken)
        {
            throw new ConflictException(MessageKeys.EquipmentLabelTaken, label);
        }

        // An empty serial number is not an identity: the register leaves it blank on most rows.
        if (string.IsNullOrWhiteSpace(serialNumber))
        {
            return;
        }

        var serialTaken = await _db.Equipment.AnyAsync(
            e => e.SerialNumber == serialNumber && (exceptId == null || e.Id != exceptId), cancellationToken);

        if (serialTaken)
        {
            throw new ConflictException(MessageKeys.EquipmentSerialTaken, serialNumber);
        }
    }

    private static void Validate(string label, string? partNumber, string? serialNumber, string range, string accuracy, int intervalDays)
    {
        // The register leaves the part and serial numbers empty on most rows (526 of 553 carry a
        // dash where the model number should be), so requiring them would make most of the register
        // uneditable - including the acceptance percentage and the reference standard. The label,
        // the range and the accuracy are what a device cannot be without.
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ValidationException(MessageKeys.EquipmentFieldsRequired);
        }

        if (string.IsNullOrWhiteSpace(range) || string.IsNullOrWhiteSpace(accuracy))
        {
            throw new ValidationException(MessageKeys.EquipmentFieldsRequired);
        }

        if (intervalDays is < 1 or > 3650)
        {
            throw new ValidationException(MessageKeys.EquipmentIntervalRange);
        }
    }

    private static EquipmentDto ToDto(Equipment e, string departmentNameAr, string departmentNameEn, DateTime now)
    {
        var state = e.StateAt(now);
        int? daysUntilDue = e.NextDueAtUtc is null
            ? null
            // Whole lab days between today and the due date, so a device due today reads 0 and a
            // 360-day certificate reads 360, the same numbers the inspection list shows.
            : (int)Math.Floor((LabClock.Local(e.NextDueAtUtc.Value).Date - LabClock.Local(now).Date).TotalDays);

        var labels = Messages.StateLabels(state);

        return new EquipmentDto(
            e.Id,
            e.Label,
            e.PartNumber,
            e.SerialNumber,
            e.Range,
            e.Accuracy,
            e.ImagePath,
            e.QrToken,
            e.DepartmentId,
            departmentNameAr,
            departmentNameEn,
            e.CalibrationIntervalDays,
            e.LastCalibratedAtUtc,
            e.NextDueAtUtc,
            e.IsOutOfService,
            state.ToString(),
            labels.Ar,
            labels.En,
            daysUntilDue,
            e.Version,
            e.IsArchived,
            e.ReferenceStandardName,
            e.ReferenceStandardCertificate,
            e.ReferenceStandardDueAtUtc,
            e.AcceptancePercentFs,
            e.DeviceType,
            e.ModelType,
            e.Manufacture,
            e.ResolutionValue,
            // The rest of the device record the old system shows on its البيانات الأساسية screen.
            DeviceCode: e.DeviceCode,
            ClassificationCode: e.ClassificationCode,
            ActivityCode: e.ActivityCode,
            RankCode: e.RankCode,
            CentreCode: e.CentreCode,
            ResponsibleName: e.ResponsibleName,
            ResponsibleRegisterNumber: e.ResponsibleRegisterNumber,
            CalibrationLocation: e.CalibrationLocation,
            CalibrationLocation2: e.CalibrationLocation2,
            CalibrationWeek: e.CalibrationWeek,
            CalibrationYear: e.CalibrationYear,
            CalibrationWeek2: e.CalibrationWeek2,
            CalibrationYear2: e.CalibrationYear2,
            LastCalibrationDate: e.LastCalibrationDate,
            LastCalibrationDate2: e.LastCalibrationDate2,
            LastReportDate: e.LastReportDate,
            PurchaseDate: e.PurchaseDate,
            ServiceStartDate: e.ServiceStartDate,
            RepairCode: e.RepairCode,
            RepairState: e.RepairState,
            CalibratingEngineer: e.CalibratingEngineer,
            SupplierName: e.SupplierName,
            ItemName: e.ItemName,
            Notes: e.Notes,
            Workshop: e.Workshop,
            AcceptanceCriteria: e.AcceptanceCriteria);
    }
}
