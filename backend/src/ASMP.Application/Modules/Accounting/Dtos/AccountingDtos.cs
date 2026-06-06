namespace ASMP.Application.Modules.Accounting.Dtos;

public sealed record AccountListItemDto(
    long Id, Guid PublicId, string AccountCode, string Name, string? NameAr,
    byte AccountTypeId, string AccountTypeCode, string AccountTypeName, char NormalBalance,
    long? ParentId, byte Level, bool IsPostable, bool IsSystem, bool IsActive,
    string? Description, DateTime CreatedAt, decimal Balance);

public sealed record AccountDetailDto(
    long Id, Guid PublicId, string AccountCode, string Name, string? NameAr,
    byte AccountTypeId, string AccountTypeName, long? ParentId, byte Level,
    bool IsPostable, bool IsSystem, bool IsActive, string? Description, decimal Balance);

public sealed record CreateAccountRequest(
    string AccountCode, string Name, string? NameAr, byte AccountTypeId,
    long? ParentId, bool IsPostable, string? Description);

public sealed record UpdateAccountRequest(
    string Name, string? NameAr, bool IsPostable, bool IsActive, string? Description);

public sealed record JournalLineDto(
    long Id, int LineNumber, long AccountId, string AccountCode, string AccountName,
    string? Description, decimal DebitAmount, decimal CreditAmount,
    long? CustomerId, long? SupplierId);

public sealed record JournalEntryListItemDto(
    long Id, string EntryNumber, DateOnly EntryDate, string Description,
    string? ReferenceType, long? ReferenceId, byte Status,
    decimal TotalDebit, decimal TotalCredit, DateTime CreatedAt);

public sealed record JournalEntryDetailDto(
    long Id, Guid PublicId, string EntryNumber, DateOnly EntryDate, string Description,
    string? ReferenceType, long? ReferenceId, byte Status,
    decimal TotalDebit, decimal TotalCredit, DateTime? PostedAt,
    IReadOnlyList<JournalLineDto> Lines);

public sealed record CreateManualJournalRequest(
    DateOnly EntryDate, string Description, IReadOnlyList<ManualJournalLineRequest> Lines);

public sealed record ManualJournalLineRequest(
    long AccountId, decimal DebitAmount, decimal CreditAmount, string? Description,
    long? CustomerId, long? SupplierId);

public sealed record ExpenseCategoryDto(long Id, string Code, string Name, string? NameAr, long? AccountId, bool IsActive);

public sealed record ExpenseListItemDto(
    long Id, string ExpenseNumber, DateOnly ExpenseDate, string CategoryName,
    decimal Amount, decimal TaxAmount, decimal TotalAmount, byte Status, string Description);

public sealed record ExpenseDetailDto(
    long Id, string ExpenseNumber, long CategoryId, string CategoryName,
    DateOnly ExpenseDate, decimal Amount, decimal TaxAmount, decimal TotalAmount,
    string Description, string? VendorName, byte? PaymentMethodId, string? ReferenceNumber,
    string? AttachmentUrl, byte Status, long? JournalEntryId);

public sealed record CreateExpenseRequest(
    long CategoryId, DateOnly ExpenseDate, decimal Amount, decimal TaxAmount,
    string Description, string? VendorName, byte? PaymentMethodId,
    string? ReferenceNumber, string? AttachmentUrl);

public sealed record GlAccountMovementDto(
    long AccountId, string AccountCode, string AccountName, byte AccountTypeId,
    decimal OpeningDebit, decimal OpeningCredit, decimal PeriodDebit, decimal PeriodCredit,
    decimal ClosingDebit, decimal ClosingCredit, decimal Balance);

public sealed record GeneralLedgerResultDto(
    DateOnly From, DateOnly To, IReadOnlyList<GlAccountMovementDto> Accounts);

public sealed record TrialBalanceLineDto(
    long AccountId, string AccountCode, string AccountName, byte AccountTypeId,
    decimal Debit, decimal Credit, decimal Balance);

public sealed record TrialBalanceResultDto(DateOnly AsOf, IReadOnlyList<TrialBalanceLineDto> Lines);

public sealed record ProfitAndLossLineDto(string Section, long AccountId, string AccountCode, string AccountName, decimal Amount);

public sealed record ProfitAndLossResultDto(
    DateOnly From, DateOnly To, decimal TotalRevenue, decimal TotalExpenses,
    decimal NetProfit, IReadOnlyList<ProfitAndLossLineDto> Lines);

public sealed record SubLedgerBalanceDto(long PartyId, string PartyName, string PartyCode, decimal Balance);

public sealed record FinancialSummaryDto(
    DateOnly AsOf,
    decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity,
    decimal AccountsReceivable, decimal AccountsPayable, decimal CashBalance);

public sealed record DailyProfitTrendPointDto(
    DateOnly Date, decimal Revenue, decimal Expenses, decimal NetProfit);

public sealed record DailyProfitTrendResultDto(
    DateOnly From, DateOnly To, IReadOnlyList<DailyProfitTrendPointDto> Points);

public sealed record PostingRuleDto(
    int Id, string DocumentType, string? LineType, long? DebitAccountId, long? CreditAccountId,
    string Description, bool IsActive);

public sealed record PostingRuleListItemDto(
    int Id, string DocumentType, string? LineType,
    long? DebitAccountId, string? DebitAccountCode, string? DebitAccountName,
    long? CreditAccountId, string? CreditAccountCode, string? CreditAccountName,
    string Description, bool IsActive);

public sealed record UpdatePostingRuleRequest(
    bool? IsActive, long? DebitAccountId, long? CreditAccountId, string? Description);

public sealed record FiscalPeriodDto(
    long Id, string Name, DateOnly StartDate, DateOnly EndDate, byte Status,
    long? BranchId, DateTime? ClosedAt);

public sealed record CreateFiscalPeriodRequest(
    string Name, DateOnly StartDate, DateOnly EndDate, long? BranchId);
