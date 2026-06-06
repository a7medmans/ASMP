using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Modules.Accounting.Dtos;

public sealed record AccountingExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);

public sealed record ExpenseCategoryPeriodTotalDto(
    long CategoryId,
    string CategoryCode,
    string CategoryName,
    decimal Amount,
    int ExpenseCount);

public sealed record AccountingReportExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    DateOnly From,
    DateOnly To,
    DateOnly? AsOf,
    ProfitAndLossResultDto ProfitAndLoss,
    IReadOnlyList<ExpenseCategoryPeriodTotalDto> ExpenseCategories,
    TrialBalanceResultDto? TrialBalance,
    ProfitAndLossResultDto? PriorProfitAndLoss);

public sealed record JournalAuditExportEntryDto(
    long Id,
    string EntryNumber,
    DateOnly EntryDate,
    DateTime CreatedAt,
    DateTime? PostedAt,
    byte Status,
    string? ReferenceType,
    long? ReferenceId,
    string Description,
    decimal TotalDebit,
    decimal TotalCredit,
    IReadOnlyList<JournalLineDto> Lines);

public sealed record JournalAuditExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    DateOnly From,
    DateOnly To,
    string FiltersNote,
    IReadOnlyList<JournalAuditExportEntryDto> Entries);

public sealed record TrialBalanceExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    TrialBalanceResultDto TrialBalance);

public sealed record ExpenseRegisterExportLineDto(
    DateOnly ExpenseDate,
    string ExpenseNumber,
    string CategoryName,
    string Description,
    string? VendorName,
    string? PaymentMethodName,
    decimal Amount,
    decimal TaxAmount,
    decimal TotalAmount);

public sealed record ExpenseRegisterCategoryTotalDto(
    string CategoryName,
    decimal TotalAmount,
    int ExpenseCount);

public sealed record ExpenseRegisterExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    DateOnly From,
    DateOnly To,
    string FiltersNote,
    IReadOnlyList<ExpenseRegisterExportLineDto> Lines,
    IReadOnlyList<ExpenseRegisterCategoryTotalDto> CategoryTotals,
    int TotalCount,
    decimal GrandTotal);

public sealed record GeneralLedgerExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    DateOnly From,
    DateOnly To,
    string FiltersNote,
    IReadOnlyList<GlAccountMovementDto> Accounts);

public sealed record ChartOfAccountsExportLineDto(
    long Id,
    Guid PublicId,
    string AccountCode,
    string AccountName,
    string? AccountNameAr,
    byte AccountTypeId,
    string AccountTypeName,
    string NormalBalance,
    long? ParentId,
    string? ParentAccountCode,
    string? ParentAccountName,
    int Level,
    bool IsPostable,
    bool IsSystem,
    bool IsActive,
    string? Description,
    DateTime CreatedAt,
    decimal Balance);

public sealed record ChartOfAccountsExportPackageDto(
    SalesReportExportContextDto Context,
    string BranchName,
    DateOnly AsOf,
    string FiltersNote,
    IReadOnlyList<ChartOfAccountsExportLineDto> Accounts);
