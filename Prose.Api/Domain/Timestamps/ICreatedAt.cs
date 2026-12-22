using Prose.Api.Domain.Primitives;

namespace Prose.Api.Domain.Timestamps;

internal interface ICreatedAt : ITimestamp
{
    DateTimeOffset Value { get; set; }
}
