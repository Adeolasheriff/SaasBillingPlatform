using FluentValidation;

namespace SaasBilling_Platform.Middleware;

public static class ValidationMiddleware
{
    // Call this inside each controller action
    public static IResult? Validate<T>(T request, IValidator<T> validator)
    {
        var result = validator.Validate(request);
        if (result.IsValid) return null;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray()
            );

        return Results.BadRequest(new
        {
            statusCode = 400,
            message = "Validation failed",
            errors
        });
    }
}