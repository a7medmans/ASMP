using System.Diagnostics;
using System.Text.Json;
using Asp.Versioning;
using ASMP.Application.Common;
using FluentValidation;

namespace ASMP.Api.Middleware;

internal sealed class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex, logger);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception ex, ILogger logger)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString();
        var apiVersion = context.GetRequestedApiVersion()?.ToString() ?? "1.0";

        var (status, code, title, detail) = ex switch
        {
            ValidationException vex => (
                StatusCodes.Status400BadRequest,
                "Validation.Failed",
                "Validation error",
                string.Join("; ", vex.Errors.Select(e => e.ErrorMessage))),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Auth.Unauthorized",
                "Unauthorized",
                ex.Message),

            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource.NotFound",
                "Not found",
                ex.Message),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal.ServerError",
                "An unexpected error occurred",
                "حدث خطأ غير متوقع. يرجى المحاولة لاحقاً."),
        };

        if (status >= 500)
        {
            logger.LogError(ex, "Unhandled exception. CorrelationId={CorrelationId}", correlationId);
        }
        else
        {
            logger.LogWarning(ex, "Handled exception. CorrelationId={CorrelationId} Code={Code}", correlationId, code);
        }

        var response = ApiResponse<object>.Fail(
            title,
            new ApiError(code, detail, status),
            ApiMeta.Create(correlationId, apiVersion));

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}

internal sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault()
            ?? Activity.Current?.Id
            ?? Guid.NewGuid().ToString("N");

        context.Items["CorrelationId"] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
