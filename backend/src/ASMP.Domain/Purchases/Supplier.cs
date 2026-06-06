using ASMP.Domain.Common;

namespace ASMP.Domain.Purchases;

public sealed class Supplier : Entity, IAuditable, ISoftDelete
{
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
    public int PaymentTermsDays { get; set; } = 30;
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }

    public ICollection<SupplierBranchAccount> BranchAccounts { get; set; } = [];
}

public sealed class SupplierBranchAccount : Entity
{
    public long SupplierId { get; set; }
    public long BranchId { get; set; }
    public decimal Balance { get; set; }
    public decimal CreditLimit { get; set; }

    public Supplier Supplier { get; set; } = default!;
}
