using System.Text.Json;
using ASMP.Application.Abstractions.Audit;
using ASMP.Domain.Audit;
using ASMP.Infrastructure.Persistence;

namespace ASMP.Infrastructure.Audit;

internal sealed class AuditService(AsmpDbContext db) : IAuditService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    public async Task RecordAsync(
        long? branchId,
        long? userId,
        string entitySchema,
        string entityTable,
        long entityId,
        string action,
        object? oldValues = null,
        object? newValues = null,
        string? correlationId = null,
        CancellationToken ct = default)
    {
        db.Set<AuditEvent>().Add(new AuditEvent
        {
            OccurredAt = DateTime.UtcNow,
            BranchId = branchId,
            UserId = userId,
            CorrelationId = correlationId,
            EntitySchema = entitySchema,
            EntityTable = entityTable,
            EntityId = entityId,
            Action = action,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues, JsonOpts),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues, JsonOpts),
        });
        await db.SaveChangesAsync(ct);
    }
}
