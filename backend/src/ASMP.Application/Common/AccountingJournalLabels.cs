namespace ASMP.Application.Common;

public static class AccountingJournalLabels
{
    private static readonly Dictionary<byte, string> StatusLabels = new()
    {
        [1] = "مسودة",
        [2] = "مرحّل",
        [3] = "ملغى",
    };

    private static readonly Dictionary<string, string> ReferenceLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sales_invoice"] = "فاتورة مبيعات",
        ["purchase_invoice"] = "فاتورة مشتريات",
        ["goods_receipt"] = "استلام بضاعة",
        ["expense"] = "مصروف",
        ["customer_payment"] = "تحصيل عميل",
        ["customer_payment_bnpl"] = "تحصيل آجل (تابي/تمارا)",
        ["customer_payment_credit"] = "تحصيل على الحساب",
        ["supplier_payment"] = "دفع مورد",
        ["supplier_refund"] = "استرداد من مورد",
        ["supplier_credit_application"] = "تطبيق رصيد مسترد",
        ["purchase_return"] = "مرتجع مشتريات",
        ["sales_return"] = "مرتجع مبيعات",
        ["bnpl_settlement_payout"] = "تسوية تابي/تمارا",
        ["service_order"] = "أمر صيانة",
        ["stock_adjustment"] = "تسوية مخزون",
        ["manual"] = "قيد يدوي",
        ["manual_journal"] = "قيد يدوي",
        ["customer_payment_bank"] = "تحصيل بنكي",
        ["supplier_refund_bank"] = "استرداد بنكي من مورد",
    };

    public static string Status(byte status) =>
        StatusLabels.TryGetValue(status, out var label) ? label : status.ToString();

    public static string FormatReference(string? referenceType, long? referenceId)
    {
        if (string.IsNullOrWhiteSpace(referenceType))
            return "قيد يدوي";

        var label = ReferenceLabels.TryGetValue(referenceType, out var ar)
            ? ar
            : referenceType.Replace('_', ' ');

        return referenceId.HasValue ? $"{label} #{referenceId}" : label;
    }
}
