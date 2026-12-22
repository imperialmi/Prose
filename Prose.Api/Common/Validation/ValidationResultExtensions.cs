using FluentValidation.Results;
using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Common.Validation;

internal static class ValidationResultExtensions
{
    extension(ValidationResult result)
    {
        public IReadOnlyList<Error> ValidationErrors =>
            result.Errors.ConvertAll(
                failure => Error.Validation(
                    code: failure.PropertyName,
                    description: failure.ErrorMessage));
    }
}
