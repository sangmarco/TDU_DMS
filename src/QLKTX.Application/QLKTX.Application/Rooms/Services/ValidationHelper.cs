using FluentValidation;

namespace QLKTX.Application.Rooms.Services;

internal static class ValidationHelper
{
    public static string? GetError<T>(IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid
            ? null
            : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }
}
