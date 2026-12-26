using CRbooru.Models;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Extensions;

public static class PaginationExtensions
{
    public static async Task<List<T>> PaginateAsync<T>(this IQueryable<T> query, PaginationInfo pagination)
    {
        Console.WriteLine(query.ToQueryString());
        return await query
            .Skip(pagination.SkipAmount())
            .Take(pagination.ClampedLimit())
            .ToListAsync();
    }
    
    public static async Task<ResponsePage<T>> ToResponsePageAsync<T>(this IQueryable<T> query, int page, int limit)
    {
        var totalCount = await query.CountAsync();
        var pagination = new PaginationInfo(page, totalCount, limit);

        var items = await query
            .PaginateAsync(pagination);

        return new ResponsePage<T>(items, pagination);
    }
}