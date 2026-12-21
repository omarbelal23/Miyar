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
    int ItemCount = 0);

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

        return rows
            .Select(row => row with { Summary = AuditText.Translate(row.Summary) })
            .ToList();
    }
}
