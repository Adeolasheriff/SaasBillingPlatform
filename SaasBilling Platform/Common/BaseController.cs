using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace SaasBillingPlatform.API.Common;

[ApiController]
public class BaseController : ControllerBase
{
    protected async Task<IActionResult?> ValidateAsync<T>(T request, IValidator<T> validator)
    {
        var result = await validator.ValidateAsync(request);
        if (result.IsValid) return null;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray());

        return BadRequest(new { message = "Validation failed", errors });
    }

    protected IActionResult HandleResult<T>(Core.Common.Result<T> result)
    {
        return result.IsSuccess
            ? StatusCode(result.StatusCode, result.Value)
            : StatusCode(result.StatusCode, new { error = result.Error });
    }
}