using Miyar.Application.Abstractions;
using Miyar.Domain.Entities;

namespace Miyar.Application.Common;

/// <summary>
/// The single place that decides what a user is allowed to see.
/// Every query that touches equipment goes through one of these methods,
/// so department scoping cannot be forgotten in a new endpoint.
/// </summary>
public static class QueryExtensions
{
    public static IQueryable<Equipment> VisibleTo(this IQueryable<Equipment> query, ICurrentUser user)
    {
        if (user.IsAdmin)
        {
            return query;
        }

        var departmentId = user.DepartmentId;
        return departmentId is null
            ? query.Where(_ => false)
            : query.Where(e => e.DepartmentId == departmentId.Value);
    }

    public static IQueryable<Department> VisibleTo(this IQueryable<Department> query, ICurrentUser user)
    {
        if (user.IsAdmin)
        {
            return query;
        }

        var departmentId = user.DepartmentId;
        return departmentId is null
            ? query.Where(_ => false)
            : query.Where(d => d.Id == departmentId.Value);
    }

    public static IQueryable<T> Page<T>(this IQueryable<T> query, int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize is < 1 or > 200 ? 20 : pageSize;
        return query.Skip((safePage - 1) * safeSize).Take(safeSize);
    }
}
