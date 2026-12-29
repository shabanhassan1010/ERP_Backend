using ErpSystem.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpSystem.Infrastructure.Repositories;

public static class QueryableExtensions
{
    // The last step of every list: count all the rows, then read one page. Sort before calling it, or the pages can repeat rows.
    public static async Task<PagedResult<T>> ToPageAsync<T>(this IQueryable<T> rows, PageRequest query, CancellationToken cancellationToken)
    {
        return new PagedResult<T>
        {
            TotalCount = await rows.CountAsync(cancellationToken),
            Items = await rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken),
            Page = query.Page,
            PageSize = query.PageSize
        };
    }
}
