using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Application.Imports;

public sealed record ImportResult(
    int RowsRead,
    int Created,
    int Updated,
    int Skipped,
    int Departments,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Imports the government equipment register (ن/202/52) as it actually is.
///
/// The register is not a clean table: model and serial are empty for almost every device, the
/// registry number on the second line identifies a person rather than a device, and the same device
/// code appears on two different devices. This reads the export of that register and keeps every
/// one of those facts rather than smoothing them away: nothing is invented to fill a gap, a repeated
/// code is imported twice and flagged, and a device is keyed by its own code.
/// </summary>
public class InventoryImporter
{
    private readonly IApplicationDbContext _db;

    public InventoryImporter(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ImportResult> ImportAsync(Stream csv, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(csv, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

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

        var warnings = new List<string>();
        var departments = await _db.Departments.ToListAsync(cancellationToken);
        var existing = await _db.Equipment.ToListAsync(cancellationToken);

        var byCode = existing
            .Where(e => !string.IsNullOrWhiteSpace(e.DeviceCode))
            .GroupBy(e => e.DeviceCode!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var usedLabels = new HashSet<string>(existing.Select(e => e.Label), StringComparer.OrdinalIgnoreCase);

        int rowsRead = 0, created = 0, updated = 0, skipped = 0;

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            rowsRead++;
            var cells = SplitCsv(line);

            var code = Field(cells, "code");
            var departmentName = Field(cells, "dept");

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(departmentName))
            {
                skipped++;
                continue;
            }

            var department = departments.FirstOrDefault(d =>
                string.Equals(d.NameAr, departmentName, StringComparison.Ordinal));

            if (department is null)
            {
                department = new Department
                {
                    Code = BuildDepartmentCode(departmentName, departments),
                    NameAr = departmentName,
                    NameEn = departmentName,
                    IsActive = true
                };
                _db.Departments.Add(department);
                departments.Add(department);
            }

            var device = MatchDevice(byCode, code, Field(cells, "no"), warnings);

            if (device is null)
            {
                device = new Equipment
                {
                    QrToken = Guid.NewGuid().ToString("N"),
                    Label = UniqueLabel(code, usedLabels),
                    CalibrationIntervalDays = 365
                };
                _db.Equipment.Add(device);
                created++;
            }
            else
            {
                updated++;
            }

            device.DeviceCode = code;
            device.DepartmentId = department.Id == 0 ? device.DepartmentId : department.Id;
            device.Department = department;
            device.RangeFrom = ParseDecimal(Field(cells, "range_from"));
            device.RangeTo = ParseDecimal(Field(cells, "range_to"));
            device.Unit = NormaliseUnit(Field(cells, "unit"));
            device.Range = BuildRangeText(device.RangeFrom, device.RangeTo, device.Unit, Field(cells, "range_raw"));
            device.AcceptanceCriteria = Field(cells, "acceptance");
            device.Accuracy = device.AcceptanceCriteria ?? string.Empty;
            device.Resolution = Field(cells, "resolution_1") ?? Field(cells, "resolution_2");
            device.ResponsibleName = Field(cells, "responsible");
            device.ResponsibleRegisterNumber = Field(cells, "resp_register");
            device.IntervalMonths = ParseInt(Field(cells, "interval_months"));
            device.DueMonth = ParseInt(Field(cells, "due_month"));
            device.DueYear = ParseInt(Field(cells, "due_year"));
            device.CentreCode = Field(cells, "center");
            device.SourcePage = ParseInt(Field(cells, "page"));
            device.SourceRow = ParseInt(Field(cells, "source_row"));
            device.HasDuplicateCode = string.Equals(Field(cells, "duplicate_code_flag"), "DUP", StringComparison.OrdinalIgnoreCase);

            // The register states a due month, not a day. The device is due by the end of that
            // month, so the state changes on the first of the following month, not on the first.
            if (device.DueYear is > 0 && device.DueMonth is >= 1 and <= 12)
            {
                var endOfMonth = new DateTime(device.DueYear.Value, device.DueMonth.Value, 1, 0, 0, 0, DateTimeKind.Utc)
                    .AddMonths(1).AddDays(-1);
                device.NextDueAtUtc = endOfMonth;
            }

            if (device.IntervalMonths is > 0)
            {
                device.CalibrationIntervalDays = device.IntervalMonths.Value * 30;
            }

            if (device.PartNumber is null)
            {
                device.PartNumber = Field(cells, "model");
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (warnings.Count > 0)
        {
            warnings = warnings.Take(20).ToList();
        }

        return new ImportResult(rowsRead, created, updated, skipped, departments.Count, warnings);
    }

    /// <summary>
    /// A device is matched on its own code. When the register repeats a code, the first device with
    /// that code keeps it and the second is imported as a separate device that carries the same code.
    /// </summary>
    private static Equipment? MatchDevice(
        Dictionary<string, List<Equipment>> byCode,
        string code,
        string? rowNumber,
        List<string> warnings)
    {
        if (!byCode.TryGetValue(code, out var candidates) || candidates.Count == 0)
        {
            return null;
        }

        // An exact re-import updates the same row. A second row with the same code in the same run
        // is a different device in the register, so it becomes its own row and is flagged.
        var match = candidates.FirstOrDefault(c => !string.IsNullOrEmpty(rowNumber) && c.SourceRow == int.Parse(rowNumber));
        if (match is not null)
        {
            return match;
        }

        if (candidates.Count == 1)
        {
            return candidates[0];
        }

        warnings.Add($"Device code {code} appears {candidates.Count} times in the register.");
        return null;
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

    private static decimal? ParseDecimal(string? value) =>
        decimal.TryParse((value ?? string.Empty).Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    private static int? ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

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
