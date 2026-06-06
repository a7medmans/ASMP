using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;

namespace ASMP.Application.Modules.Accounting.Queries;

public sealed record ListPostingRulesQuery() : IQuery<IReadOnlyList<PostingRuleListItemDto>>;

internal sealed class ListPostingRulesQueryHandler(IAccountingDataAccess data)
    : IQueryHandler<ListPostingRulesQuery, IReadOnlyList<PostingRuleListItemDto>>
{
    public Task<IReadOnlyList<PostingRuleListItemDto>> HandleAsync(ListPostingRulesQuery query, CancellationToken ct) =>
        data.ListPostingRulesAsync(ct);
}

public sealed record ListFiscalPeriodsQuery(long? BranchId) : IQuery<IReadOnlyList<FiscalPeriodDto>>;

internal sealed class ListFiscalPeriodsQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<ListFiscalPeriodsQuery, IReadOnlyList<FiscalPeriodDto>>
{
    public async Task<IReadOnlyList<FiscalPeriodDto>> HandleAsync(ListFiscalPeriodsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        var branchId = branch.IsSuccess ? branch.Value : query.BranchId;
        return await data.ListFiscalPeriodsAsync(branchId, ct);
    }
}
