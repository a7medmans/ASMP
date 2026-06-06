using ASMP.Domain.Common;

namespace ASMP.Domain.Customers;

public sealed class CustomerNote : Entity, IAuditable, ISoftDelete
{
    public long CustomerId { get; set; }
    public string Content { get; set; } = default!;
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }

    public Customer Customer { get; set; } = default!;

    public static CustomerNote Create(long customerId, string content, bool isPinned, long? userId)
    {
        return new CustomerNote
        {
            CustomerId = customerId,
            Content = content.Trim(),
            IsPinned = isPinned,
            CreatedBy = userId,
        };
    }

    public void Update(string content, bool isPinned, long? userId)
    {
        Content = content.Trim();
        IsPinned = isPinned;
        UpdatedBy = userId;
    }

    public void SoftDelete(long? userId)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = userId;
    }
}

public sealed class CustomerActivity : Entity
{
    public long CustomerId { get; set; }
    public CustomerActivityType Type { get; set; }
    public string Description { get; set; } = default!;
    public long? UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer Customer { get; set; } = default!;

    public static CustomerActivity Create(long customerId, CustomerActivityType type, string description, long? userId) =>
        new()
        {
            CustomerId = customerId,
            Type = type,
            Description = description,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
        };
}

public enum CustomerActivityType : byte
{
    Created = 1,
    Updated = 2,
    Deleted = 3,
    NoteAdded = 4,
    NoteUpdated = 5,
    NoteDeleted = 6,
}
