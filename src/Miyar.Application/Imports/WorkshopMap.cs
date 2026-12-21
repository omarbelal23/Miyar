using System.Text.Json;
using System.Text.RegularExpressions;

namespace Miyar.Application.Imports;

/// <summary>
/// The reviewed table that says which lab calibrates a device from a given workshop, and what the
/// workshop is called on paper. It is data, not code: the names come from the lab's own register,
/// the table is read from a file, and a name that is not in it is reported rather than guessed at.
/// </summary>
internal sealed class WorkshopMap
{
    private static readonly object Gate = new();
    private static WorkshopMap? _cached;
    private static string? _cachedPath;

    private readonly Dictionary<string, Entry> _byKey = new(StringComparer.Ordinal);
    private readonly List<LabEntry> _labs = new();

    public string? DefaultLab { get; private init; }

    public static WorkshopMap? Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        lock (Gate)
        {
            if (_cached is not null && _cachedPath == path)
            {
                return _cached;
            }

            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);

            var map = new WorkshopMap
            {
                DefaultLab = document.RootElement.TryGetProperty("defaultLab", out var fallback)
                    ? fallback.GetString()
                    : null
            };

            // The labs the table points at, with the names they should carry as departments. A lab
            // named in the table but missing from the database is created from here, so the table is
            // the single place that decides what the departments are called.
            if (document.RootElement.TryGetProperty("labs", out var labs))
            {
                foreach (var lab in labs.EnumerateArray())
                {
                    var code = lab.TryGetProperty("code", out var codeValue) ? codeValue.GetString() : null;
                    var nameAr = lab.TryGetProperty("nameAr", out var arValue) ? arValue.GetString() : null;
                    var nameEn = lab.TryGetProperty("nameEn", out var enValue) ? enValue.GetString() : null;

                    if (!string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(nameAr))
                    {
                        map._labs.Add(new LabEntry(code!, nameAr!, string.IsNullOrWhiteSpace(nameEn) ? nameAr! : nameEn!));
                    }
                }
            }

            if (document.RootElement.TryGetProperty("workshops", out var workshops))
            {
                foreach (var workshop in workshops.EnumerateArray())
                {
                    var lab = workshop.TryGetProperty("lab", out var labValue) ? labValue.GetString() : null;
                    var printed = workshop.TryGetProperty("workshop", out var nameValue) ? nameValue.GetString() : null;
                    var entry = new Entry(lab, printed);

                    if (workshop.TryGetProperty("keys", out var keys))
                    {
                        foreach (var key in keys.EnumerateArray())
                        {
                            var normalised = Normalise(key.GetString());

                            if (normalised.Length > 0)
                            {
                                map._byKey[normalised] = entry;
                            }
                        }
                    }
                }
            }

            _cached = map;
            _cachedPath = path;

            return map;
        }
    }

    /// <summary>The labs this table uses, in the order the file lists them.</summary>
    public IReadOnlyList<LabEntry> Labs => _labs;

    public string? LabFor(string workshop) => _byKey.TryGetValue(Normalise(workshop), out var entry) ? entry.Lab : null;

    public string? WorkshopFor(string workshop) => _byKey.TryGetValue(Normalise(workshop), out var entry) ? entry.Workshop : null;

    /// <summary>Same normalisation the table was built with: ه/ة, أ/ا, brackets, dashes, spacing.</summary>
    private static string Normalise(string? value)
    {
        var text = (value ?? string.Empty).Trim().Replace("\n", " ");

        text = Regex.Replace(text, @"[\u064B-\u0652\u0640]", string.Empty);
        text = text.Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ة', 'ه').Replace('ى', 'ي');
        text = text.Replace('(', ' ').Replace(')', ' ').Replace('-', ' ');
        text = Regex.Replace(text, @"(?<=[^\d\s])(?=\d)", " ");

        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private sealed record Entry(string? Lab, string? Workshop);

    internal sealed record LabEntry(string Code, string NameAr, string NameEn);
}
