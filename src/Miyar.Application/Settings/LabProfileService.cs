using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Domain.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Entities;

namespace Miyar.Application.Settings;

/// <summary>
/// The laboratory's own identity: the name, address and telephone numbers printed in the
/// certificate's LABORATORY DATA block. It belongs to the lab, not to a department, so it is typed
/// once here and prints on every certificate whichever section did the work.
/// </summary>
public sealed class LabProfileService
{
    public const string NameArKey = "lab.nameAr";
    public const string NameEnKey = "lab.nameEn";
    public const string AddressArKey = "lab.addressAr";
    public const string AddressEnKey = "lab.addressEn";
    public const string TelephonesKey = "lab.telephones";
    public const string FaxesKey = "lab.faxes";

    private static readonly string[] Keys =
    {
        NameArKey, NameEnKey, AddressArKey, AddressEnKey, TelephonesKey, FaxesKey
    };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public LabProfileService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<LabProfileDto> GetAsync(CancellationToken cancellationToken)
    {
        var values = await _db.AppSettings
            .AsNoTracking()
            .Where(s => Keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        string? Get(string key) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

        return new LabProfileDto(
            Get(NameArKey),
            Get(NameEnKey),
            Get(AddressArKey),
            Get(AddressEnKey),
            Get(TelephonesKey),
            Get(FaxesKey));
    }

    public async Task<LabProfileDto> SetAsync(LabProfileDto request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.EquipmentArchiveAdminOnly);
        }

        var incoming = new Dictionary<string, string?>
        {
            [NameArKey] = request.NameAr,
            [NameEnKey] = request.NameEn,
            [AddressArKey] = request.AddressAr,
            [AddressEnKey] = request.AddressEn,
            [TelephonesKey] = request.Telephones,
            [FaxesKey] = request.Faxes
        };

        var existing = await _db.AppSettings
            .Where(s => Keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, cancellationToken);

        foreach (var (key, raw) in incoming)
        {
            var value = string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();

            if (existing.TryGetValue(key, out var row))
            {
                if (value is null)
                {
                    // Clearing a field is a real answer: the row goes, and the sheet prints its
                    // placeholder rather than a blank that looks filled in.
                    _db.AppSettings.Remove(row);
                    continue;
                }

                row.Value = value;
                row.UpdatedAtUtc = DateTime.UtcNow;
                continue;
            }

            if (value is not null)
            {
                _db.AppSettings.Add(new AppSetting { Key = key, Value = value });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(cancellationToken);
    }
}

/// <summary>One lab's identity as it prints. Every field may be empty, and empty prints a placeholder.</summary>
public sealed record LabProfileDto(
    string? NameAr,
    string? NameEn,
    string? AddressAr,
    string? AddressEn,
    string? Telephones,
    string? Faxes);
