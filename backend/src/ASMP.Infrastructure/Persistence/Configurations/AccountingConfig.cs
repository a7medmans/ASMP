using ASMP.Domain.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASMP.Infrastructure.Persistence.Configurations;

public sealed class AccountTypeConfig : IEntityTypeConfiguration<AccountType>
{
    public void Configure(EntityTypeBuilder<AccountType> b)
    {
        b.ToTable("account_types");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.NormalBalance).HasMaxLength(1).IsRequired();
    }
}

public sealed class ChartOfAccountConfig : IEntityTypeConfiguration<ChartOfAccount>
{
    public void Configure(EntityTypeBuilder<ChartOfAccount> b)
    {
        b.ToTable("chart_of_accounts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.AccountCode).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.AccountCode).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasOne(x => x.AccountType).WithMany().HasForeignKey(x => x.AccountTypeId);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class FiscalPeriodConfig : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> b)
    {
        b.ToTable("fiscal_periods");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Status).HasConversion<byte>();
    }
}

public sealed class JournalEntryConfig : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> b)
    {
        b.ToTable("journal_entries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.EntryNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.EntryNumber }).IsUnique();
        b.HasIndex(x => x.IdempotencyKey).IsUnique();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.ReferenceType).HasMaxLength(50);
        b.Property(x => x.IdempotencyKey).HasMaxLength(100);
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.TotalDebit).HasColumnType("decimal(19,4)");
        b.Property(x => x.TotalCredit).HasColumnType("decimal(19,4)");
        b.HasMany(x => x.Lines).WithOne(x => x.JournalEntry).HasForeignKey(x => x.JournalEntryId);
    }
}

public sealed class JournalEntryLineConfig : IEntityTypeConfiguration<JournalEntryLine>
{
    public void Configure(EntityTypeBuilder<JournalEntryLine> b)
    {
        b.ToTable("journal_entry_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.DebitAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.CreditAmount).HasColumnType("decimal(19,4)");
        b.HasIndex(x => new { x.JournalEntryId, x.LineNumber }).IsUnique();
        b.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId);
    }
}

public sealed class PostingRuleConfig : IEntityTypeConfiguration<PostingRule>
{
    public void Configure(EntityTypeBuilder<PostingRule> b)
    {
        b.ToTable("posting_rules");
        b.HasKey(x => x.Id);
        b.Property(x => x.DocumentType).HasMaxLength(50).IsRequired();
        b.Property(x => x.LineType).HasMaxLength(50);
        b.Property(x => x.Description).HasMaxLength(200).IsRequired();
        b.HasOne(x => x.DebitAccount).WithMany().HasForeignKey(x => x.DebitAccountId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CreditAccount).WithMany().HasForeignKey(x => x.CreditAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExpenseCategoryConfig : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> b)
    {
        b.ToTable("expense_categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(200);
        b.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class ExpenseConfig : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> b)
    {
        b.ToTable("expenses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.PublicId).IsRequired();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.ExpenseNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.BranchId, x.ExpenseNumber }).IsUnique();
        b.Property(x => x.Amount).HasColumnType("decimal(19,4)");
        b.Property(x => x.TaxAmount).HasColumnType("decimal(19,4)");
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.VendorName).HasMaxLength(200);
        b.Property(x => x.ReferenceNumber).HasMaxLength(100);
        b.Property(x => x.AttachmentUrl).HasMaxLength(500);
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
    }
}
