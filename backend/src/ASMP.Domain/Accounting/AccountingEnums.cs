namespace ASMP.Domain.Accounting;

public enum AccountNormalBalance : byte
{
    Debit = 1,
    Credit = 2,
}

public enum JournalEntryStatus : byte
{
    Draft = 1,
    Posted = 2,
    Void = 3,
}

public enum FiscalPeriodStatus : byte
{
    Open = 1,
    Closed = 2,
}

public enum ExpenseStatus : byte
{
    Draft = 1,
    Posted = 2,
    Void = 3,
}
