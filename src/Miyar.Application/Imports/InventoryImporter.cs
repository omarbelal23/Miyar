using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Application.Imports;

/// <summary>
/// Brings the lab's own files in: the equipment register (حصر) and the calibration follow-up
/// (خطة / متابعة), as Excel workbooks, plus the register's CSV export for older copies.
///
/// The register is not a clean table: model and serial are empty for almost every device, the
/// registry number next to a person's name identifies that person rather than the device, and the
/// same device code appears on two different devices. This reads the file as it is and keeps every
/// one of those facts rather than smoothing them away: nothing is invented to fill a gap, a repeated
/// code is imported twice and flagged, and a device is keyed by its own code.
///
/// The follow-up is not a register: it names the same devices with their months. It updates what it
/// holds and never creates a device, and it never records a calibration: a done calibration needs a
/// result and a certificate, and that stays the lab's own act.
/// </summary>
public class InventoryImporter
{
    private readonly IApplicationDbContext _db;

    public InventoryImporter(IApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// True when the file is used to fill the fields of devices that are already on the register:
    /// no device is created, no department is created or renamed, and a code the register does not
    /// know is reported instead of invented. This is how a device type is filled in from the
    /// source file without the import deciding anything about departments.
    /// </summary>
    public bool FillOnly { get; set; }

    /// <summary>
    /// Folder holding the reviewed workshop-to-lab table. When it is set, a register import takes
    /// each device's lab from the table and its workshop as text, and creates no workshop department.
    /// </summary>
    public string? MappingPath { get; set; }

    /// <summary>Which table in that folder to use: the one-lab table by default, the labs table on request.</summary>
    public string MappingFile { get; set; } = "import-mapping.json";

    /// <summary>
    /// True only for the pass that converts the register's workshop departments into labs: after the
    /// devices move, every department that is not one of the table's labs is archived (kept, hidden),
    /// and anyone standing on one is moved to the lab their workshop belongs to.
    /// </summary>
    public bool ArchiveLeftoverDepartments { get; set; }

    private WorkshopMap? _map;

    public async Task<ImportResult> ImportAsync(Stream stream, string? fileName = null, CancellationToken cancellationToken = default)
    {
        _map = WorkshopMap.Load(string.IsNullOrWhiteSpace(MappingPath)
            ? null
            : Path.Combine(MappingPath, MappingFile));

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        var looksLikeWorkbook = fileName?.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) == true
            || fileName?.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase) == true
            || IsZip(buffer);

        buffer.Position = 0;

        return looksLikeWorkbook
            ? await ImportWorkbookAsync(buffer, cancellationToken)
            : await ImportCsvAsync(buffer, cancellationToken);
    }

    private static bool IsZip(Stream stream)
    {
        var head = new byte[4];
        var read = stream.Read(head, 0, 4);
        stream.Position = 0;
        return read == 4 && head[0] == 0x50 && head[1] == 0x4B;
    }

    // ------------------------------------------------------------------ workbook

    private async Task<ImportResult> ImportWorkbookAsync(Stream stream, CancellationToken cancellationToken)
    {
        XLWorkbook workbook;

        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception)
        {
            throw new ImportFormatException(
                "الملف ليس ملف Excel يمكن قراءته. احفظه بصيغة xlsx من Excel ثم ارفعه مرة أخرى.");
        }

        using (workbook)
        {
            var sheet = PickSheet(workbook);
            var header = FindHeader(sheet)
                ?? throw new ImportFormatException(
                    "لم أجد صف العناوين في الملف. المتوقع صف فيه Code و P.N و S.N مثل نماذج ن/202/52.");

            var profile = ProfileFor(sheet, header);
            var rows = ReadRows(sheet, profile, out var skips, out var warnings, out var executedMarks);
            var year = ReadYear(sheet, profile);

            return profile.Kind == ImportKinds.FollowUp
                ? await ApplyFollowUpAsync(rows, skips, warnings, executedMarks, year, sheet.Name, cancellationToken)
                : await ApplyRegisterAsync(rows, skips, warnings, year, sheet.Name, ImportKinds.Register, cancellationToken);
        }
    }

    private static IXLWorksheet PickSheet(XLWorkbook workbook)
    {
        // The lab's files carry a single sheet. When there are several, take the one that looks like
        // a register rather than the first one, which is often a cover.
        foreach (var sheet in workbook.Worksheets)
        {
            if (FindHeader(sheet) is not null)
            {
                return sheet;
            }
        }

        return workbook.Worksheets.First();
    }

    /// <summary>The header row is the row that names the columns: Code, P.N, S.N.</summary>
    private static int? FindHeader(IXLWorksheet sheet)
    {
        var lastRow = Math.Min(sheet.LastRowUsed()?.RowNumber() ?? 0, 30);

        for (var row = 1; row <= lastRow; row++)
        {
            var texts = Cells(sheet, row, 1, 30);

            if (texts.Any(t => Is(texts, t, "code") || Is(texts, t, "كود"))
                && texts.Any(t => Is(texts, t, "p.n") || Is(texts, t, "الموديل"))
                && texts.Any(t => Is(texts, t, "s.n") || Is(texts, t, "المسلسل")))
            {
                return row;
            }
        }

        return null;
    }

    private static bool Is(IReadOnlyList<string> cells, string value, string expected) =>
        string.Equals(value.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Both of the lab's sheets come from the same government template, so the columns are known;
    /// the register has no month grid, the follow-up does, and that is what tells them apart.
    /// </summary>
    private static SheetProfile ProfileFor(IXLWorksheet sheet, int headerRow)
    {
        var header = Cells(sheet, headerRow, 1, 30);
        var next = Cells(sheet, headerRow + 1, 1, 30);

        var codeColumn = header
            .Select((text, index) => (text, index))
            .First(x => string.Equals(x.text.Trim(), "Code", StringComparison.OrdinalIgnoreCase) || string.Equals(x.text.Trim(), "كود", StringComparison.Ordinal))
            .index + 1;

        var months = header
            .Select((text, index) => (text, index))
            .Where(x => int.TryParse(x.text.Trim(), out var month) && month is >= 1 and <= 12)
            .Select(x => x.index + 1)
            .ToArray();

        var hasPlanMarker = header.Any(t => t.Trim() is "Date" or "CalCal.Due date" || t.Trim().StartsWith("Date", StringComparison.OrdinalIgnoreCase));
        var planWord = header.Any(t => t.Trim().StartsWith("Plan", StringComparison.OrdinalIgnoreCase))
            || next.Any(t => t.Trim().StartsWith("Interval", StringComparison.OrdinalIgnoreCase));

        // A month grid of 12 columns is the follow-up, whether or not the plan row survived.
        if (months.Length >= 12 && codeColumn >= 4)
        {
            return new SheetProfile
            {
                Kind = ImportKinds.FollowUp,
                No = 1,
                Description = 3,
                Code = codeColumn,
                Model = codeColumn + 1,
                Serial = codeColumn + 2,
                Range = codeColumn + 3,
                Responsible = codeColumn + 4,
                Interval = codeColumn + 5,
                Date = codeColumn + 6,
                Acceptance = 24,
                Resolution = 25,
                Months = months
            };
        }

        _ = hasPlanMarker;
        _ = planWord;

        return new SheetProfile
        {
            Kind = ImportKinds.Register,
            No = 1,
            Description = 2,
            Code = codeColumn,
            Model = codeColumn + 1,
            Serial = codeColumn + 2,
            Range = codeColumn + 3,
            Responsible = codeColumn + 4,
            Interval = codeColumn + 5,
            Date = codeColumn + 6,
            Centre = codeColumn + 7,
            Week = codeColumn + 8,
            Acceptance = codeColumn + 9,
            Resolution = codeColumn + 11,
            Months = Array.Empty<int>()
        };
    }

    private sealed class SheetProfile
    {
        public string Kind { get; init; } = ImportKinds.Register;
        public int No { get; init; }
        public int Description { get; init; }
        public int Code { get; init; }
        public int Model { get; init; }
        public int Serial { get; init; }
        public int Range { get; init; }
        public int Responsible { get; init; }
        public int Interval { get; init; }
        public int Date { get; init; }
        public int Centre { get; init; }
        public int Week { get; init; }
        public int Acceptance { get; init; }
        public int Resolution { get; init; }
        public int[] Months { get; init; } = Array.Empty<int>();
    }

    private static List<RegisterRow> ReadRows(
        IXLWorksheet sheet,
        SheetProfile profile,
        out List<ImportSkip> skips,
        out List<string> warnings,
        out int executedMarks)
    {
        skips = new List<ImportSkip>();
        warnings = new List<string>();
        var rows = new List<RegisterRow>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var marks = 0;
        var page = 0;
        RegisterRow? pending = null;

        for (var row = 1; row <= lastRow; row++)
        {
            var number = Text(sheet, row, profile.No);
            var description = Text(sheet, row, profile.Description);
            var code = Clean(Text(sheet, row, profile.Code));

            // Page footers name the page; the register repeats them for tracing back.
            var pageMatch = Regex.Match(description + " " + Text(sheet, row, 1), @"Page\s*\(\s*(\d+)", RegexOptions.IgnoreCase);
            if (pageMatch.Success && int.TryParse(pageMatch.Groups[1].Value, out var pageNumber))
            {
                page = pageNumber;
            }

            var hasNumber = double.TryParse(number, NumberStyles.Any, CultureInfo.InvariantCulture, out _);

            if (hasNumber && LooksLikeCode(code))
            {
                var item = new RegisterRow
                {
                    SourceRow = row,
                    Page = page,
                    Code = code,
                    Department = CleanDepartment(description),
                    Model = Dash(Text(sheet, row, profile.Model)),
                    Serial = Dash(Text(sheet, row, profile.Serial)),
                    RangeRaw = Clean(Text(sheet, row, profile.Range)),
                    Responsible = Clean(Text(sheet, row, profile.Responsible)),
                    IntervalMonths = ParseInt(Text(sheet, row, profile.Interval)),
                    DueDate = ParseDate(sheet, row, profile.Date),
                    Centre = Clean(Text(sheet, row, profile.Centre)),
                    Week = ParseInt(Text(sheet, row, profile.Week)),
                    Acceptance = Clean(Text(sheet, row, profile.Acceptance)),
                    Resolution = Clean(Text(sheet, row, profile.Resolution))
                };

                if (seen.TryGetValue(code, out var firstRow))
                {
                    warnings.Add($"الكود {code} مكرر في الملف: السطر {firstRow} والسطر {row}. كل صف يُستورد كجهاز مستقل ويُعلَّم بأن كوده مكرر.");
                }
                else
                {
                    seen[code] = row;
                }

                if (string.IsNullOrWhiteSpace(item.Department))
                {
                    skips.Add(new ImportSkip(row, code, "noDepartment", null));
                    pending = null;
                    continue;
                }

                rows.Add(item);
                pending = item;
                continue;
            }

            // The row under a device carries what the template prints on a second line: its type,
            // its unit, and the registry number of the person responsible for it.
            // The template repeats its column headings at the top of every page. A heading row is
            // not a device's second line: reading it as one would name the device "Item Description"
            // and count the twelve month numbers as twelve execution marks.
            if (IsTableHeader(description, code) || IsTableHeader(description, number))
            {
                continue;
            }

            if (pending is not null && !hasNumber && !string.IsNullOrWhiteSpace(description))
            {
                if (!IsHeading(description))
                {
                    pending.DeviceType = CleanType(description);
                    pending.Unit = Clean(Text(sheet, row, profile.Range));
                    pending.ResponsibleRegister = ExtractRegister(Text(sheet, row, profile.Responsible));
                }

                if (profile.Months.Length > 0)
                {
                    foreach (var column in profile.Months)
                    {
                        var cell = Text(sheet, row, column).Trim();

                        if (cell.Length > 0 && cell is not "/" and not "-")
                        {
                            marks++;
                            pending.PlanMonth ??= Array.IndexOf(profile.Months, column) + 1;
                        }
                    }
                }

                continue;
            }

            if (hasNumber && string.IsNullOrWhiteSpace(code))
            {
                skips.Add(new ImportSkip(row, null, "noCode", Clean(description)));
            }
        }

        executedMarks = marks;
        return rows;
    }

    private static int ReadYear(IXLWorksheet sheet, SheetProfile profile)
    {
        var top = Math.Min(sheet.LastRowUsed()?.RowNumber() ?? 0, 10);

        for (var row = 1; row <= top; row++)
        {
            for (var column = 1; column <= 30; column++)
            {
                var text = Text(sheet, row, column);
                var match = Regex.Match(text, @"\b(20\d{2})\b");

                if (match.Success && int.TryParse(match.Groups[1].Value, out var year))
                {
                    return year;
                }
            }
        }

        // A register states its year in the due dates; the follow-up in its title.
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

        for (var row = 1; row <= lastRow; row++)
        {
            var date = ParseDate(sheet, row, profile.Date);

            if (date is not null)
            {
                return date.Value.Year;
            }
        }

        return DateTime.UtcNow.Year;
    }

    // ------------------------------------------------------------------ writing

    private async Task<ImportResult> ApplyRegisterAsync(
        List<RegisterRow> rows,
        List<ImportSkip> skips,
        List<string> warnings,
        int year,
        string? sheet,
        string kind,
        CancellationToken cancellationToken)
    {
        // The labs the table names must exist before any device is placed: otherwise a device whose
        // workshop belongs to a lab that is not a department yet finds nothing to move to and stays
        // where it was, which is exactly the mistake this pass is meant to fix.
        if (_map is not null && !FillOnly)
        {
            await EnsureLabsAsync(cancellationToken);
        }

        var departments = await _db.Departments.ToListAsync(cancellationToken);
        var existing = await _db.Equipment.ToListAsync(cancellationToken);

        var byCode = existing
            .Where(e => !string.IsNullOrWhiteSpace(e.DeviceCode))
            .GroupBy(e => e.DeviceCode!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var usedLabels = new HashSet<string>(existing.Select(e => e.Label), StringComparer.OrdinalIgnoreCase);

        int created = 0, updated = 0, typesFilled = 0;

        foreach (var item in rows)
        {
            if (FillOnly && !byCode.ContainsKey(item.Code))
            {
                skips.Add(new ImportSkip(item.SourceRow, item.Code, "codeNotInRegister", null));
                continue;
            }

            string? unmappedWorkshop = null;
            var department = _map is not null
                ? MapDepartment(departments, item.Department!, out unmappedWorkshop)
                : FindDepartment(departments, item.Department!);

            if (unmappedWorkshop is not null)
            {
                warnings.Add($"الورشة «{unmappedWorkshop}» ليست في جدول المطابقة: الجهاز بقي على قسمه الحالي، والورشة تُكتب كما هي. لم يُخمَّن له معمل.");
            }

            if (department is null && FillOnly)
            {
                // Fill mode leaves the device on the department it already has. A workshop name
                // that matches no department is not an error here; it is simply not this pass's job.
                department = null;
            }
            else if (department is null && _map is null)
            {
                department = new Department
                {
                    Code = BuildDepartmentCode(item.Department!, departments),
                    NameAr = item.Department!.Trim(),
                    NameEn = item.Department!.Trim(),
                    IsActive = true
                };
                _db.Departments.Add(department);
                departments.Add(department);
            }

            var device = MatchDevice(byCode, item, warnings);

            if (device is null && FillOnly)
            {
                skips.Add(new ImportSkip(item.SourceRow, item.Code, "codeNotInRegister", null));
                continue;
            }

            if (device is null)
            {
                device = new Equipment
                {
                    QrToken = Guid.NewGuid().ToString("N"),
                    Label = UniqueLabel(item.Code, usedLabels),
                    CalibrationIntervalDays = 365
                };
                _db.Equipment.Add(device);
                created++;

                if (!byCode.TryGetValue(item.Code, out var list))
                {
                    byCode[item.Code] = list = new List<Equipment>();
                }

                list.Add(device);
            }
            else
            {
                updated++;
            }

            device.DeviceCode = item.Code;

            // The workshop is text on the device, from the reviewed table when there is one, and
            // exactly as the register prints it when there is not.
            if (_map is not null && !FillOnly)
            {
                device.Workshop = _map.WorkshopFor(item.Department!) ?? item.Department;
            }

            // Fill mode never moves a device: its department is the lab that calibrates it, and the
            // workshop on the row is text, not a decision this pass is allowed to make.
            if (department is not null && !FillOnly)
            {
                device.Department = department;

                if (department.Id != 0)
                {
                    device.DepartmentId = department.Id;
                }
            }

            if (item.DeviceType is not null && string.IsNullOrWhiteSpace(device.DeviceType))
            {
                device.DeviceType = item.DeviceType;
                typesFilled++;
            }
            device.PartNumber = item.Model ?? device.PartNumber;
            device.SerialNumber = item.Serial ?? device.SerialNumber;
            device.RangeFrom = ParseRange(item.RangeRaw).from ?? device.RangeFrom;
            device.RangeTo = ParseRange(item.RangeRaw).to ?? device.RangeTo;
            device.Unit = NormaliseUnit(item.Unit) ?? device.Unit;
            device.Range = BuildRangeText(device.RangeFrom, device.RangeTo, device.Unit, item.RangeRaw);
            device.AcceptanceCriteria = item.Acceptance ?? device.AcceptanceCriteria;
            device.Accuracy = device.AcceptanceCriteria ?? string.Empty;
            device.Resolution = item.Resolution ?? device.Resolution;
            device.ResponsibleName = item.Responsible ?? device.ResponsibleName;
            device.ResponsibleRegisterNumber = item.ResponsibleRegister ?? device.ResponsibleRegisterNumber;
            device.IntervalMonths = item.IntervalMonths ?? device.IntervalMonths;
            device.DueMonth = item.DueDate?.Month ?? device.DueMonth;
            device.DueYear = item.DueDate?.Year ?? device.DueYear;
            device.PlanYear = year;
            device.PlanWeek = item.Week ?? device.PlanWeek;
            device.CentreCode = item.Centre ?? device.CentreCode;
            device.SourcePage = item.Page > 0 ? item.Page : device.SourcePage;
            device.SourceRow = item.SourceRow;
            device.HasDuplicateCode = byCode.TryGetValue(item.Code, out var same) && same.Count > 1;

            // The register states a due month, not a day. The device is due by the end of that
            // month, so the state changes on the first of the following month, not on the first.
            if (device.DueYear is > 0 && device.DueMonth is >= 1 and <= 12)
            {
                device.NextDueAtUtc = new DateTime(device.DueYear.Value, device.DueMonth.Value, 1, 0, 0, 0, DateTimeKind.Utc)
                    .AddMonths(1).AddDays(-1);
            }

            if (device.IntervalMonths is > 0)
            {
                device.CalibrationIntervalDays = device.IntervalMonths.Value * 30;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var archived = new List<string>();
        var moves = new List<ImportUserMove>();

        if (_map is not null && !FillOnly && ArchiveLeftoverDepartments)
        {
            await ArchiveLeftoverDepartmentsAsync(archived, moves, warnings, cancellationToken);
        }

        return new ImportResult(
            FillOnly ? ImportKinds.Fill : kind,
            sheet,
            rows.Count + skips.Count,
            created,
            updated,
            skips.Count,
            departments.Count,
            0,
            0,
            year,
            typesFilled,
            skips.Take(100).ToList(),
            warnings.Take(20).ToList(),
            archived,
            moves);
    }

    /// <summary>
    /// The follow-up names the same devices and their months. It never creates a device: a code the
    /// register does not have is reported with its line, because inventing a device from a plan would
    /// put something on the register that nobody counted.
    /// </summary>
    private async Task<ImportResult> ApplyFollowUpAsync(
        List<RegisterRow> rows,
        List<ImportSkip> skips,
        List<string> warnings,
        int executedMarks,
        int year,
        string? sheet,
        CancellationToken cancellationToken)
    {
        var existing = await _db.Equipment.ToListAsync(cancellationToken);
        var byCode = existing
            .Where(e => !string.IsNullOrWhiteSpace(e.DeviceCode))
            .GroupBy(e => e.DeviceCode!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var departments = await _db.Departments.ToListAsync(cancellationToken);
        int matched = 0, updated = 0;

        foreach (var item in rows)
        {
            if (!byCode.TryGetValue(item.Code, out var devices) || devices.Count == 0)
            {
                skips.Add(new ImportSkip(item.SourceRow, item.Code, "codeNotInRegister", null));
                continue;
            }

            matched++;

            foreach (var device in devices)
            {
                var before = (device.DeviceType, device.Unit, device.ResponsibleName, device.IntervalMonths, device.PlanWeek, device.PlanYear);

                device.DeviceType ??= item.DeviceType;
                device.Unit = NormaliseUnit(item.Unit) ?? device.Unit;
                device.ResponsibleName ??= item.Responsible;
                device.ResponsibleRegisterNumber ??= item.ResponsibleRegister;
                device.IntervalMonths ??= item.IntervalMonths;
                device.AcceptanceCriteria ??= item.Acceptance;
                device.Resolution ??= item.Resolution;
                device.PlanYear = year;
                device.PlanWeek = item.PlanMonth ?? device.PlanWeek;

                if (item.Department is not null)
                {
                    var department = FindDepartment(departments, item.Department);

                    if (department is not null && device.DepartmentId == 0)
                    {
                        device.Department = department;
                    }
                }

                if (device.RangeFrom is null && device.RangeTo is null && item.RangeRaw is not null)
                {
                    device.RangeFrom = ParseRange(item.RangeRaw).from;
                    device.RangeTo = ParseRange(item.RangeRaw).to;
                    device.Range = BuildRangeText(device.RangeFrom, device.RangeTo, device.Unit, item.RangeRaw);
                }

                var after = (device.DeviceType, device.Unit, device.ResponsibleName, device.IntervalMonths, device.PlanWeek, device.PlanYear);

                if (!before.Equals(after))
                {
                    updated++;
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (executedMarks > 0)
        {
            warnings.Add($"الملف يحمل {executedMarks} علامة تنفيذ في شبكة الشهور. لم أسجّل معايرة منها: المعايرة تحتاج نتيجة ورقم شهادة، وذلك عملك أنت لا عمل الاستيراد. سُجّل الشهر المخطَّط على الجهاز فقط.");
        }

        return new ImportResult(
            ImportKinds.FollowUp,
            sheet,
            rows.Count + skips.Count,
            0,
            updated,
            skips.Count,
            departments.Count,
            matched,
            executedMarks,
            year,
            0,
            skips.Take(100).ToList(),
            warnings.Take(20).ToList(),
            Array.Empty<string>(),
            Array.Empty<ImportUserMove>());
    }

    private async Task<ImportResult> ImportCsvAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var header = await reader.ReadLineAsync(cancellationToken) ?? string.Empty;
        var columns = SplitCsv(header);
        var index = columns
            .Select((name, position) => (name: name.Trim().TrimStart('\uFEFF').ToLowerInvariant(), position))
            .GroupBy(x => x.name)
            .ToDictionary(g => g.Key, g => g.First().position);

        string? Field(IReadOnlyList<string> cells, string name) =>
            index.TryGetValue(name, out var position) && position < cells.Count
                ? cells[position].Trim()
                : null;

        var rows = new List<RegisterRow>();
        var skips = new List<ImportSkip>();
        var lineNumber = 1;

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var cells = SplitCsv(line);
            var code = Field(cells, "code");
            var departmentName = Field(cells, "dept");

            if (string.IsNullOrWhiteSpace(code))
            {
                skips.Add(new ImportSkip(lineNumber, null, "noCode", departmentName));
                continue;
            }

            if (string.IsNullOrWhiteSpace(departmentName))
            {
                skips.Add(new ImportSkip(lineNumber, code, "noDepartment", null));
                continue;
            }

            var dueMonth = ParseInt(Field(cells, "due_month"));
            var dueYear = ParseInt(Field(cells, "due_year"));

            rows.Add(new RegisterRow
            {
                SourceRow = ParseInt(Field(cells, "source_row")) ?? lineNumber,
                Page = ParseInt(Field(cells, "page")) ?? 0,
                Code = code,
                Department = departmentName,
                DeviceType = Field(cells, "device_type"),
                Model = Field(cells, "model"),
                Serial = Field(cells, "serial"),
                RangeRaw = Field(cells, "range_raw"),
                Unit = Field(cells, "unit"),
                Responsible = Field(cells, "responsible"),
                ResponsibleRegister = Field(cells, "resp_register"),
                IntervalMonths = ParseInt(Field(cells, "interval_months")),
                DueDate = dueYear is > 0 && dueMonth is >= 1 and <= 12
                    ? new DateTime(dueYear.Value, dueMonth.Value, 1)
                    : null,
                Centre = Field(cells, "center"),
                Acceptance = Field(cells, "acceptance"),
                Resolution = Field(cells, "resolution_1") ?? Field(cells, "resolution_2")
            });
        }

        return await ApplyRegisterAsync(rows, skips, new List<string>(), 0, null, ImportKinds.Csv, cancellationToken);
    }

    /// <summary>
    /// A device is matched on its own code. When the register repeats a code, the first device with
    /// that code keeps it and the second is imported as a separate device that carries the same code.
    /// </summary>
    private static Equipment? MatchDevice(
        Dictionary<string, List<Equipment>> byCode,
        RegisterRow row,
        List<string> warnings)
    {
        if (!byCode.TryGetValue(row.Code, out var candidates) || candidates.Count == 0)
        {
            return null;
        }

        // A re-import of the same file updates the same row: the sheet line is stable for that file.
        var match = candidates.FirstOrDefault(c => c.SourceRow == row.SourceRow);

        if (match is not null)
        {
            return match;
        }

        if (candidates.Count == 1 && candidates[0].SourceRow is null)
        {
            return candidates[0];
        }

        return null;
    }

    /// <summary>
    /// Creates any lab the table names that the database does not have yet, and brings back one that
    /// was archived. The table is the single place that decides the labs and their names.
    /// </summary>
    private async Task EnsureLabsAsync(CancellationToken cancellationToken)
    {
        if (_map is null || _map.Labs.Count == 0)
        {
            return;
        }

        var departments = await _db.Departments.ToListAsync(cancellationToken);
        var changed = false;

        foreach (var lab in _map.Labs)
        {
            var existing = departments.FirstOrDefault(d =>
                string.Equals(d.Code, lab.Code, StringComparison.OrdinalIgnoreCase));

            if (existing is null)
            {
                _db.Departments.Add(new Department
                {
                    Code = lab.Code,
                    NameAr = lab.NameAr,
                    NameEn = lab.NameEn,
                    IsActive = true
                });
                changed = true;
            }
            else if (existing.IsArchived)
            {
                existing.IsArchived = false;
                existing.ArchivedAtUtc = null;
                existing.UpdatedAtUtc = DateTime.UtcNow;
                changed = true;
            }
        }

        if (changed)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// The one-way conversion of the register's workshop departments into labs. Every lab the table
    /// names is created if it is missing; every other department that holds no device is archived,
    /// not deleted; and anyone standing on an archived department moves to the lab their workshop
    /// belongs to, named in the result. A department that still holds a device is never archived:
    /// its devices would disappear from every screen but an Admin's.
    /// </summary>
    private async Task ArchiveLeftoverDepartmentsAsync(
        List<string> archived,
        List<ImportUserMove> moves,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        await EnsureLabsAsync(cancellationToken);

        var departments = await _db.Departments.ToListAsync(cancellationToken);
        var labCodes = new HashSet<string>(_map.Labs.Select(l => l.Code), StringComparer.OrdinalIgnoreCase);
        var usedByDevices = (await _db.Equipment.Select(e => e.DepartmentId).Distinct().ToListAsync(cancellationToken)).ToHashSet();
        var users = await _db.Users.ToListAsync(cancellationToken);

        foreach (var department in departments.Where(d => !d.IsArchived && !labCodes.Contains(d.Code)).ToList())
        {
            if (usedByDevices.Contains(department.Id))
            {
                warnings.Add($"القسم «{department.NameAr}» لا يزال يحمل أجهزة: لم يُؤرشف.");
                continue;
            }

            foreach (var user in users.Where(u => u.DepartmentId == department.Id))
            {
                var lab = MapDepartment(departments, department.NameAr, out _);

                if (lab is null)
                {
                    warnings.Add($"المستخدم {user.Username} على قسم «{department.NameAr}» ولا معمل له في الجدول: لم يُنقل.");
                    continue;
                }

                user.DepartmentId = lab.Id;
                user.UpdatedAtUtc = DateTime.UtcNow;
                moves.Add(new ImportUserMove(user.Username, user.FullName, department.NameAr, lab.NameAr));
            }

            department.IsArchived = true;
            department.ArchivedAtUtc = DateTime.UtcNow;
            department.UpdatedAtUtc = DateTime.UtcNow;
            archived.Add(department.NameAr);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The lab a workshop belongs to, from the reviewed table. A name the table does not know is
    /// not guessed at: the device keeps the lab the table's default names, and the name is reported.
    /// </summary>
    private Department? MapDepartment(List<Department> departments, string workshop, out string? unmapped)
    {
        unmapped = null;

        if (_map is null)
        {
            return null;
        }

        var lab = _map.LabFor(workshop);

        if (lab is null)
        {
            // No guess, no default lab: the device keeps the department it already has and the
            // name is reported, because defaulting would put a device in a lab nobody chose.
            unmapped = workshop;
            return null;
        }

        var department = departments.FirstOrDefault(d => string.Equals(d.Code, lab, StringComparison.OrdinalIgnoreCase));

        if (department is null)
        {
            unmapped = workshop;
        }

        return department;
    }

    private static Department? FindDepartment(List<Department> departments, string name) =>
        departments.FirstOrDefault(d =>
            string.Equals(d.NameAr, name, StringComparison.Ordinal)
            || string.Equals(Normalise(name), Normalise(d.NameAr), StringComparison.Ordinal));

    /// <summary>Arabic spelling drifts between copies of the register (ه/ة, أ/ا), so names are compared without it.</summary>
    private static string Normalise(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var ch in value.Trim())
        {
            var mapped = ch switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                'ـ' => '\0',
                _ => ch
            };

            if (mapped == '\0' || char.IsWhiteSpace(mapped) && builder.Length > 0 && builder[^1] == ' ')
            {
                continue;
            }

            builder.Append(mapped);
        }

        return builder.ToString().Trim();
    }

    private static string UniqueLabel(string code, HashSet<string> used)
    {
        if (used.Add(code))
        {
            return code;
        }

        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{code} #{suffix}";
            if (used.Add(candidate))
            {
                return candidate;
            }
        }
    }

    private static string BuildDepartmentCode(string name, List<Department> existing)
    {
        var letters = new string(name.Where(char.IsLetter).Take(3).ToArray());
        var baseCode = string.IsNullOrWhiteSpace(letters) ? "DEP" : letters;
        var code = baseCode;
        var suffix = 2;

        while (existing.Any(d => string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase)))
        {
            code = $"{baseCode}{suffix++}";
        }

        return code;
    }

    // ------------------------------------------------------------------ cells

    private static string Text(IXLWorksheet sheet, int row, int column)
    {
        if (row < 1 || column < 1)
        {
            return string.Empty;
        }

        var cell = sheet.Cell(row, column);

        if (cell.IsEmpty())
        {
            return string.Empty;
        }

        return cell.DataType switch
        {
            XLDataType.DateTime => cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            XLDataType.Boolean => cell.GetBoolean().ToString(),
            _ => cell.GetString()
        };
    }

    private static List<string> Cells(IXLWorksheet sheet, int row, int from, int to)
    {
        var cells = new List<string>();

        for (var column = from; column <= to; column++)
        {
            cells.Add(Text(sheet, row, column));
        }

        return cells;
    }

    private static DateTime? ParseDate(IXLWorksheet sheet, int row, int column)
    {
        var cell = sheet.Cell(row, column);

        if (cell.DataType == XLDataType.DateTime)
        {
            return cell.GetDateTime();
        }

        var text = Text(sheet, row, column).Trim();

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        // Some copies print the due date as month/year only.
        var match = Regex.Match(text, @"^(\d{1,2})\s*/\s*(20\d{2})$");

        if (match.Success
            && int.TryParse(match.Groups[1].Value, out var month)
            && int.TryParse(match.Groups[2].Value, out var year)
            && month is >= 1 and <= 12)
        {
            return new DateTime(year, month, 1);
        }

        return null;
    }

    private static bool LooksLikeCode(string code) =>
        !string.IsNullOrWhiteSpace(code)
        && !code.All(ch => ch == 'ـ' || ch == '-' || ch == '_')
        && !string.Equals(code, "Code", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(code, "كود", StringComparison.Ordinal);

    private static bool IsTableHeader(string text, string other)
    {
        var tokens = new[]
        {
            "NO", "Item Description", "Code", "كود", "عام",
            "أسم الجهاز", "اسم الجهاز", "المسئول", "المدى", "الموديل", "المسلسل", "معايير القبول"
        };
        var cleaned = text.Trim();

        return tokens.Any(t => string.Equals(cleaned, t, StringComparison.OrdinalIgnoreCase))
            || tokens.Any(t => string.Equals(other.Trim(), t, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsHeading(string text) =>
        text.Contains("الإعداد", StringComparison.Ordinal)
        || text.Contains("المر اجعه", StringComparison.Ordinal)
        || text.Contains("الأعتماد", StringComparison.Ordinal)
        || text.Contains("الأسم", StringComparison.Ordinal)
        || text.Contains("التوقيع", StringComparison.Ordinal);

    private static string Clean(string? value) => (value ?? string.Empty).Trim().TrimStart('\uFEFF').Trim();

    private static string? Dash(string? value)
    {
        var cleaned = Clean(value);

        return cleaned.Length == 0 || cleaned.All(ch => ch == 'ـ' || ch == '-' || ch == '_') ? null : cleaned;
    }

    /// <summary>"عداد ضغط مركز :" is the device's type; the colon is the template's, not the name's.</summary>
    private static string? CleanType(string? value)
    {
        var cleaned = Clean(value).TrimEnd(':', '：').Trim();

        return cleaned.Length == 0 || cleaned.All(ch => ch == 'ـ' || ch == '-' || ch == '_') ? null : cleaned;
    }

    private static string? CleanDepartment(string? value)
    {
        var cleaned = Clean(value).Replace("\r", " ").Replace("\n", " ").Trim();

        while (cleaned.Contains("  ", StringComparison.Ordinal))
        {
            cleaned = cleaned.Replace("  ", " ", StringComparison.Ordinal);
        }

        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>"سجل  : 86530" holds the person's registry number, not the device's serial.</summary>
    private static string? ExtractRegister(string? value)
    {
        var cleaned = Clean(value);
        var match = Regex.Match(cleaned, @"سجل\s*:?\s*(\d+)");

        return match.Success ? match.Groups[1].Value : null;
    }

    private static (decimal? from, decimal? to) ParseRange(string? raw)
    {
        var cleaned = Clean(raw).Replace('–', '-').Replace('—', '-');

        if (cleaned.Length == 0)
        {
            return (null, null);
        }

        var parts = cleaned.Split(':', '-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length >= 2
            && decimal.TryParse(parts[0].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var from)
            && decimal.TryParse(parts[1].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var to))
        {
            return (from, to);
        }

        return (null, null);
    }

    public static string? NormaliseUnit(string? unit)
    {
        if (string.IsNullOrWhiteSpace(unit))
        {
            return null;
        }

        var cleaned = unit.Trim().Replace("²", "2");

        return cleaned.ToLowerInvariant() switch
        {
            "mpa" => "MPa",
            "kpa" => "kPa",
            "bar" => "bar",
            "mbar" => "mbar",
            "psi" => "psi",
            "kg/cm2" => "kg/cm²",
            "mmhg" => "mmHg",
            "pa" => "Pa",
            "in.ww" => "in. ww",
            _ => cleaned
        };
    }

    private static string BuildRangeText(decimal? from, decimal? to, string? unit, string? raw)
    {
        if (from is null && to is null)
        {
            return raw ?? string.Empty;
        }

        var text = $"{Format(from)} : {Format(to)}";
        return string.IsNullOrWhiteSpace(unit) ? text : $"{text} {unit}";
    }

    private static string Format(decimal? value) =>
        value?.ToString("0.####", CultureInfo.InvariantCulture) ?? "—";

    private static int? ParseInt(string? value) =>
        int.TryParse((value ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    /// <summary>A small RFC 4180 reader: the register's names contain commas and quotes.</summary>
    private static List<string> SplitCsv(string line)
    {
        var cells = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    cells.Add(current.ToString());
                    current.Clear();
                    break;
                default:
                    current.Append(ch);
                    break;
            }
        }

        cells.Add(current.ToString());
        return cells;
    }
}
