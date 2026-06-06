using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Domain.Accounting;
using ASMP.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Accounting.Commands;

public sealed record UpdatePostingRuleCommand(int Id, UpdatePostingRuleRequest Request)
    : ICommand<Result<PostingRuleListItemDto>>;

internal sealed class UpdatePostingRuleCommandHandler(IAccountingDataAccess data, IUnitOfWork uow)
    : ICommandHandler<UpdatePostingRuleCommand, Result<PostingRuleListItemDto>>
{
    public async Task<Result<PostingRuleListItemDto>> HandleAsync(UpdatePostingRuleCommand command, CancellationToken ct)
    {
        if (!await data.PostingRuleExistsAsync(command.Id, ct))
            return Error.NotFound("PostingRule.NotFound", "قاعدة الترحيل غير موجودة");

        var req = command.Request;
        if (req.DebitAccountId is long debitId && !await IsValidAccountAsync(debitId, ct))
            return Error.Validation("PostingRule.DebitAccount", "حساب المدين غير صالح");
        if (req.CreditAccountId is long creditId && !await IsValidAccountAsync(creditId, ct))
            return Error.Validation("PostingRule.CreditAccount", "حساب الدائن غير صالح");

        await data.UpdatePostingRuleAsync(
            command.Id,
            req.IsActive,
            req.DebitAccountId,
            req.CreditAccountId,
            req.Description,
            ct);

        var list = await data.ListPostingRulesAsync(ct);
        var updated = list.FirstOrDefault(r => r.Id == command.Id);
        if (updated is null)
            return Error.NotFound("PostingRule.NotFound", "قاعدة الترحيل غير موجودة");
        return updated;
    }

    private Task<bool> IsValidAccountAsync(long accountId, CancellationToken ct) =>
        uow.Repository<ChartOfAccount>().QueryNoTracking()
            .AnyAsync(a => a.Id == accountId && a.IsActive && a.IsPostable, ct);
}

public sealed record CreateFiscalPeriodCommand(CreateFiscalPeriodRequest Request, long? BranchId)
    : ICommand<Result<FiscalPeriodDto>>;

internal sealed class CreateFiscalPeriodCommandHandler(IAccountingDataAccess data, ICurrentUser user)
    : ICommandHandler<CreateFiscalPeriodCommand, Result<FiscalPeriodDto>>
{
    public async Task<Result<FiscalPeriodDto>> HandleAsync(CreateFiscalPeriodCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.Name))
            return Error.Validation("FiscalPeriod.Name", "اسم الفترة مطلوب");
        if (req.EndDate < req.StartDate)
            return Error.Validation("FiscalPeriod.Range", "تاريخ النهاية يجب أن يكون بعد البداية");

        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var id = await data.CreateFiscalPeriodAsync(
            branch.Value, req.Name.Trim(), req.StartDate, req.EndDate, ct);

        var list = await data.ListFiscalPeriodsAsync(branch.Value, ct);
        var created = list.FirstOrDefault(p => p.Id == id);
        if (created is null)
            return Error.NotFound("FiscalPeriod.NotFound", "تعذّر إنشاء الفترة");
        return created;
    }
}

public sealed record CloseFiscalPeriodCommand(long Id) : ICommand<Result<FiscalPeriodDto>>;

internal sealed class CloseFiscalPeriodCommandHandler(IAccountingDataAccess data, ICurrentUser user)
    : ICommandHandler<CloseFiscalPeriodCommand, Result<FiscalPeriodDto>>
{
    public async Task<Result<FiscalPeriodDto>> HandleAsync(CloseFiscalPeriodCommand command, CancellationToken ct)
    {
        if (!user.UserId.HasValue) return Error.Validation("Auth.Required", "يجب تسجيل الدخول");

        var ok = await data.CloseFiscalPeriodAsync(command.Id, user.UserId.Value, ct);
        if (!ok) return Error.Validation("FiscalPeriod.Close", "الفترة غير موجودة أو مغلقة مسبقاً");

        var list = await data.ListFiscalPeriodsAsync(null, ct);
        var closed = list.FirstOrDefault(p => p.Id == command.Id);
        if (closed is null)
            return Error.NotFound("FiscalPeriod.NotFound", "الفترة غير موجودة");
        return closed;
    }
}
