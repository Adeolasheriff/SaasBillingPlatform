using System.Net;
using System.Text.Json;

namespace SaasBilling_Platform.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var isDevelopment = context.RequestServices
       .GetRequiredService<IWebHostEnvironment>()
       .IsDevelopment();

        var response = new
        {
            statusCode = context.Response.StatusCode,
            error = "An unexpected error occurred",
            detail = isDevelopment ? exception.Message : null
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}