using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Domain.Accounting;

namespace ASMP.Application.Modules.Accounting;

internal static class ExpenseDtoMapper
{
    public static ExpenseDetailDto ToDetail(Expense expense) =>
        new(
            expense.Id,
            expense.ExpenseNumber,
            expense.CategoryId,
            ExpenseCategoryDisplayName.Choose(expense.Category.Name, expense.Category.NameAr),
            expense.ExpenseDate,
            expense.Amount,
            expense.TaxAmount,
            expense.Amount + expense.TaxAmount,
            expense.Description,
            expense.VendorName,
            expense.PaymentMethodId,
            expense.ReferenceNumber,
            expense.AttachmentUrl,
            (byte)expense.Status,
            expense.JournalEntryId);
}
