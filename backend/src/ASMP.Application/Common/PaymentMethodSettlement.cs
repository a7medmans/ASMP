namespace ASMP.Application.Common;

public enum PaymentSettlementKind : byte
{
    ImmediateCash = 1,
    ImmediateBank = 2,
    OnAccount = 3,
    BnplPlatform = 4,
}

public static class PaymentMethodSettlement
{
    public const int DefaultCreditTermsDays = 30;

    public static PaymentSettlementKind Resolve(string code) =>
        code switch
        {
            "Cash" => PaymentSettlementKind.ImmediateCash,
            "Credit" => PaymentSettlementKind.OnAccount,
            "Tabby" or "Tamara" => PaymentSettlementKind.BnplPlatform,
            "Mada" or "Card" or "BankTransfer" or "Cheque" => PaymentSettlementKind.ImmediateBank,
            _ => PaymentSettlementKind.ImmediateBank,
        };

    public static bool CreatesPaymentRecord(PaymentSettlementKind kind) =>
        kind is PaymentSettlementKind.ImmediateCash
            or PaymentSettlementKind.ImmediateBank
            or PaymentSettlementKind.BnplPlatform;

    public static int BnplSettlementDays(string code) =>
        code switch
        {
            "Tamara" => 14,
            _ => 7,
        };

    public static string CustomerPaymentDocumentType(PaymentSettlementKind kind) =>
        kind switch
        {
            PaymentSettlementKind.ImmediateCash => "customer_payment",
            PaymentSettlementKind.BnplPlatform => "customer_payment_bnpl",
            _ => "customer_payment_bank",
        };

    public static string SupplierRefundDocumentType(PaymentSettlementKind kind) =>
        kind switch
        {
            PaymentSettlementKind.ImmediateCash => "supplier_refund",
            _ => "supplier_refund_bank",
        };
}
