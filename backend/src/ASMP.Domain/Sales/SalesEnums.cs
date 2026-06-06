namespace ASMP.Domain.Sales;

public enum InvoiceType : byte
{
    Standard = 1,
    Pos = 2,
    ServiceOrder = 3,
}

public enum InvoiceStatus : byte
{
    Draft = 1,
    Posted = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Void = 5,
    Returned = 6,
}

public enum InvoicePaymentStatus : byte
{
    Unpaid = 1,
    Partial = 2,
    Paid = 3,
}

public enum PaymentType : byte
{
    CustomerReceipt = 1,
    SupplierPayment = 2,
    ExpensePayment = 3,
    SupplierRefund = 4,
    SupplierCreditApplication = 5,
}

public enum PaymentRecordStatus : byte
{
    Completed = 1,
    Void = 2,
}

public enum BnplSettlementStatus : byte
{
    Pending = 1,
    Settled = 2,
    Void = 3,
}
