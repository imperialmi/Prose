using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Pagination;
using Prose.Api.Data.Pagination;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Linq.Expressions;

namespace Prose.Api.Data.Pagination;

internal static class CursorQueryableExtensions
{
    private static IOrderedQueryable<TSource> OrderBy<TSource, TValue>(
        this IQueryable<TSource> source,
        Expression<Func<TSource, TValue>> selector,
        SortDirection direction) => direction switch
        {
            SortDirection.Ascending => source.OrderBy(selector),
            SortDirection.Descending => source.OrderByDescending(selector),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };

    private static IOrderedQueryable<TSource> ThenBy<TSource, TValue>(
        this IOrderedQueryable<TSource> source,
        Expression<Func<TSource, TValue>> selector,
        SortDirection direction) => direction switch
        {
            SortDirection.Ascending => source.ThenBy(selector),
            SortDirection.Descending => source.ThenByDescending(selector),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };

    public static async Task<ErrorOr<CursorResponse>> ToCursorResponseAsync<TSource, TValue, TEntity>(
        this IQueryable<TSource> source,
        CursorPage page,
        Func<TSource, object> mapper,
        Expression<Func<TSource, TValue>> selector,
        Expression<Func<TSource, Id<TEntity>>> tiebreaker,
        CancellationToken cancellationToken = default)
        where TValue : notnull
        where TEntity : IEntity<TEntity>
    {
        if (!string.IsNullOrWhiteSpace(page.Cursor))
        {
            var key = CursorCodec.Decode<TValue, TEntity>(page.Cursor);

            if (key.IsError) return key.Errors;

            source = source.Where(
                key.Unwrap().BuildCursorPredicate(
                    selector, tiebreaker, page.Direction));
        }
        source = source
            .OrderBy(selector, page.Direction)
            .ThenBy(tiebreaker, page.Direction);

        var query = source.Take(page.Size + 1);

        var items = await query.ToListAsync(cancellationToken);

        var hasNext = items.Count > page.Size;

        if (hasNext) items.RemoveAt(items.Count - 1);

        string? nextCursor = null;

        if (hasNext && items.Count > 0)
        {
            var last = items[^1];

            nextCursor = CursorCodec.Encode(
                value: selector.Compile()(last),
                id: tiebreaker.Compile()(last));
        }
        return new CursorResponse(
            Items: [.. items.Select(mapper)],
            NextCursor: nextCursor,
            HasNext: hasNext);
    }
}
