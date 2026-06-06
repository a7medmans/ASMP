using ASMP.Domain.Common;

namespace ASMP.Domain.Accounting;

public sealed class AccountType
{
    public byte Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public char NormalBalance { get; set; }
    public byte SortOrder { get; set; }
}

public sealed class ChartOfAccount : Entity
{
    public string AccountCode { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public byte AccountTypeId { get; set; }
    public long? ParentId { get; set; }
    public byte Level { get; set; } = 1;
    public bool IsPostable { get; set; } = true;
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    public AccountType AccountType { get; set; } = default!;
    public ChartOfAccount? Parent { get; set; }
}

public sealed class FiscalPeriod : Entity
{
    public long? BranchId { get; set; }
    public string Name { get; set; } = default!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public FiscalPeriodStatus Status { get; set; } = FiscalPeriodStatus.Open;
    public DateTime? ClosedAt { get; set; }
    public long? ClosedBy { get; set; }
}

public sealed class JournalEntry : Entity
{
    public long BranchId { get; set; }
    public string EntryNumber { get; set; } = default!;
    public DateOnly EntryDate { get; set; }
    public int? FiscalPeriodId { get; set; }
    public string Description { get; set; } = default!;
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public DateTime? PostedAt { get; set; }
    public long? PostedBy { get; set; }
    public DateTime? VoidedAt { get; set; }
    public long? VoidedBy { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }

    public ICollection<JournalEntryLine> Lines { get; set; } = [];
}

public sealed class JournalEntryLine : Entity
{
    public long JournalEntryId { get; set; }
    public int LineNumber { get; set; }
    public long AccountId { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public long? CustomerId { get; set; }
    public long? SupplierId { get; set; }

    public JournalEntry JournalEntry { get; set; } = default!;
    public ChartOfAccount Account { get; set; } = default!;
}

public sealed class PostingRule
{
    public int Id { get; set; }
    public string DocumentType { get; set; } = default!;
    public string? LineType { get; set; }
    public long? DebitAccountId { get; set; }
    public long? CreditAccountId { get; set; }
    public string Description { get; set; } = default!;
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; }

    public ChartOfAccount? DebitAccount { get; set; }
    public ChartOfAccount? CreditAccount { get; set; }
}

public sealed class ExpenseCategory
{
    public long Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public long? AccountId { get; set; }
    public bool IsActive { get; set; } = true;

    public ChartOfAccount? Account { get; set; }
}

public sealed class Expense : Entity
{
    public long BranchId { get; set; }
    public string ExpenseNumber { get; set; } = default!;
    public long CategoryId { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public string Description { get; set; } = default!;
    public string? VendorName { get; set; }
    public byte? PaymentMethodId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? AttachmentUrl { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;
    public long? JournalEntryId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }

    public ExpenseCategory Category { get; set; } = default!;
}
