namespace ASMP.Domain.Audit;

public sealed class AuditEvent
{
    public long Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public long? BranchId { get; set; }
    public long? UserId { get; set; }
    public string? CorrelationId { get; set; }
    public string EntitySchema { get; set; } = default!;
    public string EntityTable { get; set; } = default!;
    public long EntityId { get; set; }
    public string Action { get; set; } = default!;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? ChangedFields { get; set; }
}
