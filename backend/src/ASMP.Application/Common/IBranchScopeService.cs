using ASMP.Domain.Common;

namespace ASMP.Application.Common;

/// <summary>يحلّ معرّفات الفروع للتقارير واللوحات مع التحقق من صلاحية المستخدم.</summary>
public interface IBranchScopeService
{
    Task<Result<IReadOnlyList<long>>> ResolveBranchIdsAsync(long? requestedBranchId, CancellationToken ct = default);
}
