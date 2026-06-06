using ASMP.Domain.Common;

namespace ASMP.Application.Common;

internal static class BranchScopeHelper
{
    public static async Task<Result<IReadOnlyList<long>>> RequireAsync(
        IBranchScopeService scope, long? requestedBranchId, CancellationToken ct)
    {
        var result = await scope.ResolveBranchIdsAsync(requestedBranchId, ct);
        if (result.IsFailure)
            return result.Error;
        if (result.Value!.Count == 0)
            return Error.Validation("Branch.Required", "يجب تحديد الفرع");
        return result;
    }
}
