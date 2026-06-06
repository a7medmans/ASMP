using ASMP.Application.Modules.Workshop.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Workshop;

namespace ASMP.Application.Abstractions.Persistence;

public interface IWorkshopDataAccess
{
    Task<string> NextVisitNumberAsync(long branchId, CancellationToken ct = default);
    Task<string> NextServiceOrderNumberAsync(long branchId, CancellationToken ct = default);

    Task<WorkshopDashboardDto> GetDashboardAsync(IReadOnlyList<long> branchIds, CancellationToken ct = default);
    Task<VehicleServiceHistoryDto> GetVehicleHistoryAsync(long vehicleId, CancellationToken ct = default);

    Task RecalculateServiceOrderTotalsAsync(long serviceOrderId, CancellationToken ct = default);

    Task<IReadOnlyList<TechnicianLookupDto>> ListTechniciansAsync(CancellationToken ct = default);

    Task<Dictionary<long, string>> GetUserDisplayNamesAsync(IEnumerable<long> userIds, CancellationToken ct = default);

    Task<IReadOnlyList<WorkshopBayDto>> ListBaysAsync(long branchId, CancellationToken ct = default);
    Task<IReadOnlyList<WorkshopServiceDto>> ListServicesAsync(bool? activeOnly, CancellationToken ct = default);
    Task<InspectionTemplateDto?> GetInspectionTemplateAsync(int? templateId, CancellationToken ct = default);

    Task<WorkshopServiceCatalog?> GetServiceByIdAsync(int id, CancellationToken ct = default);
    Task<Result<WorkshopServiceDto>> UpsertServiceAsync(int? id, UpsertWorkshopServiceRequest request, CancellationToken ct = default);
}
