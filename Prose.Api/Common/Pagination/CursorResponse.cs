namespace Prose.Api.Common.Pagination;

internal sealed record CursorResponse(
    IReadOnlyList<object> Items,
    string? NextCursor,
    bool HasNext);
