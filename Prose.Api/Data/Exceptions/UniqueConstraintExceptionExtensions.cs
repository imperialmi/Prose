using EntityFramework.Exceptions.Common;
using Npgsql;

namespace Prose.Api.Data.Exceptions;

internal static class UniqueConstraintExceptionExtensions
{
    extension(UniqueConstraintException exception)
    {
        public string? InnerConstraintName => exception.InnerException switch
        {
            PostgresException p => p.ConstraintName,
            Exception or null => null,
        };
    }
}
