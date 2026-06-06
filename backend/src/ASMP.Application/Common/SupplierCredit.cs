namespace ASMP.Application.Common;

public static class SupplierCredit
{
    public const byte SupplierCreditMethodId = 9;

    public static decimal AvailableCredit(decimal branchBalance) => Math.Max(0, -branchBalance);
}
