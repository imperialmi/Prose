using Prose.Api.Domain.Primitives;

namespace Prose.Api.Domain.Timestamps;

internal interface IPublishedAt : ITimestamp
{
    DateTimeOffset Value { get; set; }
}
