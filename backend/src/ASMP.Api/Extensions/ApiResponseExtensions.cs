using Asp.Versioning;
using ASMP.Application.Common;
using ASMP.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Extensions;

internal static class ApiResponseExtensions
{
    public static ApiMeta GetApiMeta(this HttpContext ctx)
    {
        var correlationId = ctx.Items["CorrelationId"]?.ToString();
        var version = ctx.GetRequestedApiVersion()?.ToString() ?? "1.0";
        return ApiMeta.Create(correlationId, version);
    }

    public static IResult ToApiResult<T>(this Result<T> result, HttpContext ctx)
        => result.IsSuccess
            ? Results.Ok(ApiResponse<T>.Ok(result.Value!, meta: ctx.GetApiMeta()))
            : result.Error.ToProblemResult(ctx);

    public static IResult ToApiResult(this Result result, HttpContext ctx)
        => result.IsSuccess
            ? Results.Ok(ApiResponse<object>.Ok(new { }, meta: ctx.GetApiMeta()))
            : result.Error.ToProblemResult(ctx);

    public static IResult ToApiCreated<T>(this Result<T> result, HttpContext ctx, string location)
        => result.IsSuccess
            ? Results.Created(location, ApiResponse<T>.Ok(result.Value!, meta: ctx.GetApiMeta()))
            : result.Error.ToProblemResult(ctx);

    public static IResult ToApiPaged<T>(this PagedResult<T> paged, HttpContext ctx)
        => Results.Ok(ApiPagedResponse<T>.Ok(paged, ctx.GetApiMeta()));

    public static IResult ToApiOk<T>(this T data, HttpContext ctx, string? message = null)
        => Results.Ok(ApiResponse<T>.Ok(data, message, ctx.GetApiMeta()));

    private static IResult ToProblemResult(this Error error, HttpContext ctx)
    {
        var (status, title) = error.Kind switch
        {
            ErrorKind.Validation   => (StatusCodes.Status400BadRequest, "Validation error"),
            ErrorKind.NotFound     => (StatusCodes.Status404NotFound, "Not found"),
            ErrorKind.Conflict     => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorKind.Forbidden    => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorKind.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _                      => (StatusCodes.Status500InternalServerError, "Server error"),
        };

        var response = ApiResponse<object>.Fail(
            title,
            new ApiError(error.Code, error.Message, status),
            ctx.GetApiMeta());

        return Results.Json(response, statusCode: status);
    }
}
