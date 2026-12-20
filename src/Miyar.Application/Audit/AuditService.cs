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
    string Summary);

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

        var total = await rows.CountAsync(cancellationToken);

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 200 ? 30 : query.PageSize;

        var items = await rows
            .OrderByDescending(a => a.AtUtc)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditDto(a.Id, a.AtUtc, a.UserEmail, a.Entity, a.EntityId, a.Action, a.Summary))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditDto>(items, page, pageSize, total);
    }
}
