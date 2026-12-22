using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;
using Miyar.Domain.Entities;


namespace Miyar.Application.DeviceTypes;

/// <summary>
/// The acceptance percentage belongs to a kind of device, not to a device. The register names a
/// type on every device in its own words, so the type is that name: 444 devices, eight types,
/// eight figures to fill instead of four hundred and forty-four.
/// </summary>
public sealed class DeviceTypeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public DeviceTypeService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <summary>Trimmed, whitespace-collapsed and case-folded: "عداد ضغط  المركز " and "عداد ضغط المركز" are one type.</summary>
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var collapsed = string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.ToLowerInvariant();
    }

    public async Task<IReadOnlyList<DeviceTypeDto>> ListAsync(CancellationToken cancellationToken)
    {
        var groups = await _db.Equipment
            .AsNoTracking()
            .Where(e => !e.IsArchived)
            .Select(e => new { e.DeviceType })
            .ToListAsync(cancellationToken);

        var settings = await _db.DeviceTypeSettings.AsNoTracking().ToListAsync(cancellationToken);

        return groups
            .Where(g => !string.IsNullOrWhiteSpace(g.DeviceType))
            .GroupBy(g => Normalize(g.DeviceType))
            .Where(g => g.Key.Length > 0)
            .Select(g =>
            {
                var setting = settings.FirstOrDefault(s => s.Name == g.Key);
                var display = g.Select(x => x.DeviceType!.Trim()).OrderBy(x => x.Length).First();
                return new DeviceTypeDto(g.Key, display, g.Count(), setting?.AcceptancePercentFs, setting?.EnglishName);
            })
            .OrderByDescending(d => d.DeviceCount)
            .ThenBy(d => d.DisplayName)
            .ToList();
    }

    /// <summary>The percentage a device of this type inherits, or null when nobody has set one.</summary>
    public async Task<decimal?> PercentForAsync(string? deviceType, CancellationToken cancellationToken)
    {
        var key = Normalize(deviceType);
        if (key.Length == 0)
        {
            return null;
        }

        return await _db.DeviceTypeSettings
            .AsNoTracking()
            .Where(s => s.Name == key)
            .Select(s => s.AcceptancePercentFs)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DeviceTypeDto> SetAsync(SetDeviceTypeRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.EquipmentArchiveAdminOnly);
        }

        var key = Normalize(request.Name);
        if (key.Length == 0)
        {
            throw new ValidationException(MessageKeys.DeviceTypeNameRequired);
        }

        if (request.AcceptancePercentFs is <= 0 or > 100)
        {
            throw new ValidationException(MessageKeys.AcceptancePercentRange);
        }

        var setting = await _db.DeviceTypeSettings.FirstOrDefaultAsync(s => s.Name == key, cancellationToken);
        if (setting is null)
        {
            setting = new DeviceTypeSetting { Name = key, DisplayName = request.Name.Trim() };
            _db.DeviceTypeSettings.Add(setting);
        }

        setting.AcceptancePercentFs = request.AcceptancePercentFs;
        // The English name is what the certificate prints; clearing it is a real answer, so an
        // empty box stores nothing rather than a blank that looks filled in.
        setting.EnglishName = string.IsNullOrWhiteSpace(request.EnglishName) ? null : request.EnglishName.Trim();
        setting.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        var counts = await ListAsync(cancellationToken);
        return counts.First(d => d.Name == key);
    }
}
