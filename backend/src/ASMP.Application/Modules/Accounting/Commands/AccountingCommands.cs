using ASMP.Application.Abstractions.Accounting;
using ASMP.Application.Abstractions.Audit;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Domain.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Application.Modules.Accounting.Queries;
using ASMP.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Accounting.Commands;

public sealed record CreateAccountCommand(CreateAccountRequest Request, long UserId)
    : ICommand<Result<AccountDetailDto>>;

internal sealed class CreateAccountCommandHandler(IUnitOfWork uow, IAccountingDataAccess data)
    : ICommandHandler<CreateAccountCommand, Result<AccountDetailDto>>
{
    public async Task<Result<AccountDetailDto>> HandleAsync(CreateAccountCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.AccountCode) || string.IsNullOrWhiteSpace(req.Name))
            return Error.Validation("Account.Required", "رمز الحساب والاسم مطلوبان");
        if (await data.AccountCodeExistsAsync(req.AccountCode.Trim(), null, ct))
            return Error.Validation("Account.Duplicate", "رمز الحساب مستخدم");

        var account = new ChartOfAccount
        {
            AccountCode = req.AccountCode.Trim(),
            Name = req.Name.Trim(),
            NameAr = req.NameAr?.Trim(),
            AccountTypeId = req.AccountTypeId,
            ParentId = req.ParentId,
            Level = req.ParentId.HasValue ? (byte)2 : (byte)1,
            IsPostable = req.IsPostable,
            IsSystem = false,
            IsActive = true,
            Description = req.Description?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };
        await uow.Repository<ChartOfAccount>().AddAsync(account, ct);
        await uow.SaveChangesAsync(ct);
        return await new GetAccountQueryHandler(uow).HandleAsync(new GetAccountQuery(account.Id), ct);
    }
}

public sealed record UpdateAccountCommand(long Id, UpdateAccountRequest Request) : ICommand<Result<AccountDetailDto>>;

internal sealed class UpdateAccountCommandHandler(IUnitOfWork uow)
    : ICommandHandler<UpdateAccountCommand, Result<AccountDetailDto>>
{
    public async Task<Result<AccountDetailDto>> HandleAsync(UpdateAccountCommand command, CancellationToken ct)
    {
        var a = await uow.Repository<ChartOfAccount>().GetByIdAsync(command.Id, ct);
        if (a is null) return Error.NotFound("Account.NotFound", "الحساب غير موجود");
        if (a.IsSystem) return Error.Validation("Account.System", "لا يمكن تعديل حساب النظام");

        a.Name = command.Request.Name.Trim();
        a.NameAr = command.Request.NameAr?.Trim();
        a.IsPostable = command.Request.IsPostable;
        a.IsActive = command.Request.IsActive;
        a.Description = command.Request.Description?.Trim();
        uow.Repository<ChartOfAccount>().Update(a);
        await uow.SaveChangesAsync(ct);
        return await new GetAccountQueryHandler(uow).HandleAsync(new GetAccountQuery(a.Id), ct);
    }
}

public sealed record CreateManualJournalCommand(CreateManualJournalRequest Request, long? BranchId, long UserId)
    : ICommand<Result<JournalEntryDetailDto>>;

internal sealed class CreateManualJournalCommandHandler(
    IUnitOfWork uow, IJournalPostingService posting, ICurrentUser user)
    : ICommandHandler<CreateManualJournalCommand, Result<JournalEntryDetailDto>>
{
    public async Task<Result<JournalEntryDetailDto>> HandleAsync(CreateManualJournalCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var lines = command.Request.Lines.Select(l => new JournalLineDraft(
            l.AccountId, l.DebitAmount, l.CreditAmount, l.Description, l.CustomerId, l.SupplierId)).ToList();

        var result = await posting.PostAsync(new PostJournalRequest(
            branch.Value, command.Request.EntryDate, command.Request.Description,
            "manual", 0, lines, $"manual-{Guid.NewGuid():N}"), command.UserId, ct);

        if (result.IsFailure) return result.Error;
        return await new GetJournalEntryQueryHandler(uow).HandleAsync(new GetJournalEntryQuery(result.Value), ct);
    }
}

public sealed record CreateExpenseCommand(CreateExpenseRequest Request, long? BranchId, long UserId)
    : ICommand<Result<ExpenseDetailDto>>;

internal sealed class CreateExpenseCommandHandler(IUnitOfWork uow, IAccountingDataAccess data, ICurrentUser user)
    : ICommandHandler<CreateExpenseCommand, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> HandleAsync(CreateExpenseCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        if (req.Amount <= 0) return Error.Validation("Expense.InvalidAmount", "المبلغ مطلوب");

        var category = await data.GetExpenseCategoryAsync(req.CategoryId, ct);
        if (category is null) return Error.NotFound("ExpenseCategory.NotFound", "التصنيف غير موجود");

        var expense = new Expense
        {
            BranchId = branch.Value,
            ExpenseNumber = await data.NextExpenseNumberAsync(branch.Value, ct),
            CategoryId = req.CategoryId,
            ExpenseDate = req.ExpenseDate,
            Amount = req.Amount,
            TaxAmount = req.TaxAmount,
            Description = req.Description.Trim(),
            VendorName = req.VendorName?.Trim(),
            PaymentMethodId = req.PaymentMethodId,
            ReferenceNumber = req.ReferenceNumber?.Trim(),
            AttachmentUrl = req.AttachmentUrl?.Trim(),
            Status = ExpenseStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };
        await uow.Repository<Expense>().AddAsync(expense, ct);
        await uow.SaveChangesAsync(ct);

        expense.Category = new ExpenseCategory
        {
            Id = category.Id,
            Code = category.Code,
            Name = category.Name,
            NameAr = category.NameAr,
            AccountId = category.AccountId,
            IsActive = category.IsActive,
        };
        return ExpenseDtoMapper.ToDetail(expense);
    }
}

public sealed record GetExpenseQuery(long ExpenseId, long? BranchId) : IQuery<Result<ExpenseDetailDto>>;

internal sealed class GetExpenseQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<GetExpenseQuery, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> HandleAsync(GetExpenseQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var expense = await uow.Repository<Expense>().QueryNoTracking()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == query.ExpenseId && e.BranchId == branch.Value, ct);
        if (expense is null) return Error.NotFound("Expense.NotFound", "المصروف غير موجود");

        return ExpenseDtoMapper.ToDetail(expense);
    }
}

public sealed record UpdateExpenseCommand(long ExpenseId, CreateExpenseRequest Request, long? BranchId, long UserId)
    : ICommand<Result<ExpenseDetailDto>>;

internal sealed class UpdateExpenseCommandHandler(
    IUnitOfWork uow, IAccountingDataAccess data, ICurrentUser user, IAuditService audit)
    : ICommandHandler<UpdateExpenseCommand, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> HandleAsync(UpdateExpenseCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        if (req.Amount <= 0) return Error.Validation("Expense.InvalidAmount", "المبلغ مطلوب");

        var expense = await uow.Repository<Expense>().Query()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == command.ExpenseId && e.BranchId == branch.Value, ct);
        if (expense is null) return Error.NotFound("Expense.NotFound", "المصروف غير موجود");
        if (expense.Status != ExpenseStatus.Draft)
            return Error.Validation("Expense.NotEditable", "لا يمكن تعديل مصروف مرحّل أو ملغى");

        var category = await data.GetExpenseCategoryAsync(req.CategoryId, ct);
        if (category is null) return Error.NotFound("ExpenseCategory.NotFound", "التصنيف غير موجود");

        expense.CategoryId = req.CategoryId;
        expense.ExpenseDate = req.ExpenseDate;
        expense.Amount = req.Amount;
        expense.TaxAmount = req.TaxAmount;
        expense.Description = req.Description.Trim();
        expense.VendorName = req.VendorName?.Trim();
        expense.PaymentMethodId = req.PaymentMethodId;
        expense.ReferenceNumber = req.ReferenceNumber?.Trim();
        expense.AttachmentUrl = req.AttachmentUrl?.Trim();

        uow.Repository<Expense>().Update(expense);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(expense.BranchId, command.UserId, "expenses", "expenses",
            expense.Id, "Updated", null, new { expense.ExpenseNumber }, ct: ct);

        var updated = await uow.Repository<Expense>().QueryNoTracking()
            .Include(e => e.Category)
            .FirstAsync(e => e.Id == expense.Id, ct);
        return ExpenseDtoMapper.ToDetail(updated);
    }
}

public sealed record DeleteExpenseCommand(long ExpenseId, long? BranchId, long UserId)
    : ICommand<Result<bool>>;

internal sealed class DeleteExpenseCommandHandler(IUnitOfWork uow, ICurrentUser user, IAuditService audit)
    : ICommandHandler<DeleteExpenseCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(DeleteExpenseCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var expense = await uow.Repository<Expense>().Query()
            .FirstOrDefaultAsync(e => e.Id == command.ExpenseId && e.BranchId == branch.Value, ct);
        if (expense is null) return Error.NotFound("Expense.NotFound", "المصروف غير موجود");
        if (expense.Status != ExpenseStatus.Draft)
            return Error.Validation("Expense.NotDeletable", "لا يمكن حذف مصروف مرحّل — يوجد قيد محاسبي");

        var number = expense.ExpenseNumber;
        uow.Repository<Expense>().Remove(expense);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(branch.Value, command.UserId, "expenses", "expenses",
            command.ExpenseId, "Deleted", new { ExpenseNumber = number }, null, ct: ct);

        return true;
    }
}

public sealed record PostExpenseCommand(long ExpenseId, long UserId) : ICommand<Result<ExpenseDetailDto>>;

internal sealed class PostExpenseCommandHandler(
    IUnitOfWork uow, IJournalPostingService posting, IAuditService audit)
    : ICommandHandler<PostExpenseCommand, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> HandleAsync(PostExpenseCommand command, CancellationToken ct)
    {
        var expense = await uow.Repository<Expense>().Query()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == command.ExpenseId, ct);
        if (expense is null) return Error.NotFound("Expense.NotFound", "المصروف غير موجود");
        if (expense.Status != ExpenseStatus.Draft)
            return Error.Validation("Expense.AlreadyPosted", "المصروف مرحّل مسبقاً");

        var accountId = expense.Category.AccountId;
        if (!accountId.HasValue)
        {
            accountId = await uow.Repository<ChartOfAccount>().QueryNoTracking()
                .Where(a => a.AccountCode == "6100")
                .Select(a => (long?)a.Id)
                .FirstOrDefaultAsync(ct);
        }
        if (!accountId.HasValue)
            return Error.Validation("Expense.NoAccount", "حساب المصروف غير مُعرّف");

        var jeResult = await posting.PostExpenseAsync(
            expense.BranchId, expense.Id, expense.ExpenseDate,
            expense.Amount, expense.TaxAmount, accountId.Value, command.UserId, ct);
        if (jeResult.IsFailure) return jeResult.Error;

        expense.Status = ExpenseStatus.Posted;
        expense.JournalEntryId = jeResult.Value;
        uow.Repository<Expense>().Update(expense);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(expense.BranchId, command.UserId, "expenses", "expenses",
            expense.Id, "Posted", null, new { expense.ExpenseNumber, expense.Amount }, ct: ct);

        return ExpenseDtoMapper.ToDetail(expense);
    }
}

public sealed record VoidExpenseCommand(long ExpenseId, long? BranchId, long UserId)
    : ICommand<Result<ExpenseDetailDto>>;

internal sealed class VoidExpenseCommandHandler(
    IUnitOfWork uow, IJournalPostingService posting, ICurrentUser user, IAuditService audit)
    : ICommandHandler<VoidExpenseCommand, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> HandleAsync(VoidExpenseCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var expense = await uow.Repository<Expense>().Query()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == command.ExpenseId && e.BranchId == branch.Value, ct);
        if (expense is null) return Error.NotFound("Expense.NotFound", "المصروف غير موجود");
        if (expense.Status == ExpenseStatus.Void)
            return Error.Validation("Expense.AlreadyVoided", "المصروف ملغى مسبقاً");
        if (expense.Status != ExpenseStatus.Posted)
            return Error.Validation("Expense.NotVoidable", "يمكن إلغاء المصروفات المرحّلة فقط");
        if (!expense.JournalEntryId.HasValue)
            return Error.Validation("Expense.NoJournal", "لا يوجد قيد محاسبي مرتبط بهذا المصروف");

        var reversalDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var voidResult = await posting.VoidJournalEntryAsync(
            expense.JournalEntryId.Value,
            reversalDate,
            $"إلغاء مصروف {expense.ExpenseNumber}",
            "expense_void",
            expense.Id,
            $"expense-{expense.Id}-void",
            command.UserId,
            ct);
        if (voidResult.IsFailure) return voidResult.Error;

        expense.Status = ExpenseStatus.Void;
        uow.Repository<Expense>().Update(expense);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(expense.BranchId, command.UserId, "expenses", "expenses",
            expense.Id, "Voided",
            new { expense.ExpenseNumber, expense.JournalEntryId },
            new { expense.ExpenseNumber, ReversalJournalEntryId = voidResult.Value },
            ct: ct);

        var updated = await uow.Repository<Expense>().QueryNoTracking()
            .Include(e => e.Category)
            .FirstAsync(e => e.Id == expense.Id, ct);
        return ExpenseDtoMapper.ToDetail(updated);
    }
}
