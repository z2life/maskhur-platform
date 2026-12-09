using Maskhur.Api.Common;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Helpers;

public static class QueryableExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> source, PagedQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var total = await source.CountAsync(ct);
        var items = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<T> { Items = items, Page = page, PageSize = size, TotalCount = total };
    }
}
