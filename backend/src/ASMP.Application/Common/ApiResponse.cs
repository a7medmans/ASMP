namespace ASMP.Application.Common;

public sealed record ApiResponse<T>(
    bool Success,
    T? Data,
    string? Message = null,
    ApiError? Error = null,
    ApiMeta? Meta = null)
{
    public static ApiResponse<T> Ok(T data, string? message = null, ApiMeta? meta = null)
        => new(true, data, message, null, meta);

    public static ApiResponse<T> Fail(string message, ApiError error, ApiMeta? meta = null)
        => new(false, default, message, error, meta);
}

public sealed record ApiError(string Code, string Detail, int Status);

public sealed record ApiMeta(string? CorrelationId, string ApiVersion, DateTime Timestamp)
{
    public static ApiMeta Create(string? correlationId, string apiVersion)
        => new(correlationId, apiVersion, DateTime.UtcNow);
}

public sealed record ApiPagedResponse<T>(
    bool Success,
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    long TotalItems,
    int TotalPages,
    bool HasNext,
    bool HasPrevious,
    ApiMeta? Meta = null)
{
    public static ApiPagedResponse<T> Ok(PagedResult<T> paged, ApiMeta? meta = null)
        => new(true, paged.Items, paged.Page, paged.PageSize, paged.TotalItems,
            paged.TotalPages, paged.HasNext, paged.HasPrevious, meta);
}
