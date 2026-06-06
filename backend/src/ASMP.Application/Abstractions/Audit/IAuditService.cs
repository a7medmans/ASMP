namespace ASMP.Application.Abstractions.Audit;

public interface IAuditService
{
    Task RecordAsync(
        long? branchId,
        long? userId,
        string entitySchema,
        string entityTable,
        long entityId,
        string action,
        object? oldValues = null,
        object? newValues = null,
        string? correlationId = null,
        CancellationToken ct = default);
}
