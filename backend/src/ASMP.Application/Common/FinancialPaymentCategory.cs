namespace ASMP.Application.Common;

/** تصنيف الإيرادات للتقرير المالي — كاش / شبكة / تحويل / آجل / تابي */
public enum FinancialRevenueChannel : byte
{
    Cash = 1,
    Network = 2,
    Transfer = 3,
    Credit = 4,
    Bnpl = 5,
}

public static class FinancialPaymentCategory
{
    public static string Label(FinancialRevenueChannel channel) => channel switch
    {
        FinancialRevenueChannel.Cash => "كاش",
        FinancialRevenueChannel.Network => "شبكة",
        FinancialRevenueChannel.Transfer => "تحويل",
        FinancialRevenueChannel.Credit => "آجل",
        FinancialRevenueChannel.Bnpl => "تابي/تمارا",
        _ => "أخرى",
    };

    public static FinancialRevenueChannel FromPaymentMethodCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return FinancialRevenueChannel.Network;

        return code.Trim() switch
        {
            "Cash" => FinancialRevenueChannel.Cash,
            "Mada" or "Card" => FinancialRevenueChannel.Network,
            "BankTransfer" or "Cheque" => FinancialRevenueChannel.Transfer,
            "Tabby" or "Tamara" => FinancialRevenueChannel.Bnpl,
            "Credit" => FinancialRevenueChannel.Credit,
            _ => PaymentMethodSettlement.Resolve(code) switch
            {
                PaymentSettlementKind.ImmediateCash => FinancialRevenueChannel.Cash,
                PaymentSettlementKind.OnAccount => FinancialRevenueChannel.Credit,
                PaymentSettlementKind.BnplPlatform => FinancialRevenueChannel.Bnpl,
                _ => FinancialRevenueChannel.Network,
            },
        };
    }
}
