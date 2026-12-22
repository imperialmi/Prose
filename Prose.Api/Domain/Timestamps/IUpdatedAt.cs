using Prose.Api.Domain.Primitives;

namespace Prose.Api.Domain.Timestamps;

internal interface IUpdatedAt : ITimestamp
{
    DateTimeOffset? Value { get; set; }
}
