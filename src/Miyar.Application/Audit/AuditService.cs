using Microsoft.EntityFrameworkCore;
using Miyar.Application.Abstractions;
using Miyar.Application.Common;
using Miyar.Application.Localization;
using Miyar.Domain.Common;

namespace Miyar.Application.Audit;

/// <summary>One line of the trail: who did what, to which record, and when.</summary>
public sealed record AuditDto(
    long Id,
    DateTime AtUtc,
    string? UserEmail,
    string Entity,
    string? EntityId,
    string Action,
    string Summary,
    bool IsBatch = false,
    string? BatchId = null,
    int ItemCount = 0,
    string? Subject = null);

public sealed record AuditQuery(string? Search, string? Entity, string? Action, int Page = 1, int PageSize = 30);

/// <summary>
/// The audit trail, read-only and administrator-only. Nobody edits history here: the rows are
/// written by the persistence layer as changes happen, and this only pages through them.
/// </summary>
public class AuditService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public AuditService(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<AuditDto>> ListAsync(AuditQuery query, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }

        var rows = _db.AuditEntries.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(a =>
                a.Summary.Contains(term) ||
                (a.UserEmail != null && a.UserEmail.Contains(term)) ||
                (a.EntityId != null && a.EntityId.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Entity))
        {
            var entity = query.Entity.Trim();
            rows = rows.Where(a => a.Entity == entity);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            rows = rows.Where(a => a.Action == action);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 200 ? 30 : query.PageSize;

        // A migration is one act, not four hundred lines. Rows that carry a batch are counted once
        // and shown as one entry; the rows themselves stay behind it, one request away.
        var batches = await rows
            .Where(a => a.BatchId != null)
            .GroupBy(a => a.BatchId!)
            .Select(g => new
            {
                BatchId = g.Key,
                Title = g.Max(a => a.BatchTitle),
                AtUtc = g.Max(a => a.AtUtc),
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var single = rows.Where(a => a.BatchId == null);
        var total = await single.CountAsync(cancellationToken) + batches.Count;

        var take = page == 1 ? Math.Max(pageSize - batches.Count, 1) : pageSize;
        var skip = page == 1 ? 0 : (page - 1) * pageSize - batches.Count;

        var items = await single
            .OrderByDescending(a => a.AtUtc)
            .ThenByDescending(a => a.Id)
            .Skip(Math.Max(skip, 0))
            .Take(take)
            .Select(a => new AuditDto(a.Id, a.AtUtc, a.UserEmail, a.Entity, a.EntityId, a.Action, a.Summary))
            .ToListAsync(cancellationToken);

        if (page == 1)
        {
            items.InsertRange(0, batches
                .OrderByDescending(b => b.AtUtc)
                .Select(b => new AuditDto(
                    0,
                    b.AtUtc,
                    "ترحيل معيار",
                    "Batch",
                    b.BatchId,
                    "Batch",
                    string.IsNullOrWhiteSpace(b.Title) ? "تغيير جماعي" : b.Title!,
                    true,
                    b.BatchId,
                    b.Count)));
        }

        // The rows are read as stored and translated here, never rewritten: what the database
        // holds is what was written, and what a person reads is Arabic.
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            if (!item.IsBatch)
            {
                items[index] = item with { Summary = AuditText.Translate(item.Summary) };
            }
        }

        return new PagedResult<AuditDto>(items, page, pageSize, total);
    }

    /// <summary>The rows behind one batch entry: what actually changed, still in plain Arabic.</summary>
    public async Task<IReadOnlyList<AuditDto>> BatchAsync(string batchId, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenException(MessageKeys.UserAdminOnly);
        }

        var rows = await _db.AuditEntries
            .AsNoTracking()
            .Where(a => a.BatchId == batchId)
            .OrderByDescending(a => a.AtUtc)
            .ThenByDescending(a => a.Id)
            .Take(1000)
            .Select(a => new AuditDto(a.Id, a.AtUtc, a.UserEmail, a.Entity, a.EntityId, a.Action, a.Summary))
            .ToListAsync(cancellationToken);

        // A line in a batch has to say which record it is about, by name: "قسم «معمل الكهرباء»".
        // The rows carry the record id, so the names are read once for the page, not per row.
        var departmentIds = Ids(rows, "Department");
        var equipmentIds = Ids(rows, "Equipment");
        var userIds = Ids(rows, "User");

        var departments = await _db.Departments.AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id))
            .Select(d => new { d.Id, d.NameAr })
            .ToDictionaryAsync(d => d.Id, d => d.NameAr, cancellationToken);

        var equipment = await _db.Equipment.AsNoTracking()
            .Where(e => equipmentIds.Contains(e.Id))
            .Select(e => new { e.Id, e.Label })
            .ToDictionaryAsync(e => e.Id, e => e.Label, cancellationToken);

        var users = await _db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Username })
            .ToDictionaryAsync(u => u.Id, u => u.Username, cancellationToken);

        return rows.Select(row =>
        {
            var summary = AuditText.Translate(row.Summary);
            var id = int.TryParse(row.EntityId, out var parsed) ? parsed : 0;

            string? subject = row.Entity switch
            {
                "Department" when departments.TryGetValue(id, out var name) => $"قسم «{name}»",
                "Equipment" when equipment.TryGetValue(id, out var label) => $"جهاز «{label}»",
                "User" when users.TryGetValue(id, out var username) => $"حساب «{username}»",
                _ => null
            };

            // Archiving a department is one fact, and the stored diff is three columns of machinery.
            if (row.Entity == "Department" && summary.Contains("مؤرشف") && summary.Contains("نعم"))
            {
                summary = $"أُرشف في {AuditText.Moment(row.AtUtc)}؛ بقي محفوظًا واختفى من القوائم";
            }

            return row with { Summary = summary, Subject = subject };
        }).ToList();
    }

    private static List<int> Ids(IEnumerable<AuditDto> rows, string entity) =>
        rows.Where(r => r.Entity == entity)
            .Select(r => int.TryParse(r.EntityId, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
}
