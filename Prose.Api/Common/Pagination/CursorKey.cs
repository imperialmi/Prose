using Prose.Api.Domain.Primitives;

namespace Prose.Api.Common.Pagination;

internal readonly record struct CursorKey<TValue, TEntity>(TValue Value, Id<TEntity> Id)
    where TValue : notnull
    where TEntity : IEntity<TEntity>;
