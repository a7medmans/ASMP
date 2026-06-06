using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Customers;

namespace ASMP.Application.Modules.Customers.Services;

internal static class CustomerActivityWriter
{
    public static async Task RecordAsync(
        IUnitOfWork uow,
        long customerId,
        CustomerActivityType type,
        string description,
        long? userId,
        CancellationToken ct)
    {
        var activity = CustomerActivity.Create(customerId, type, description, userId);
        await uow.Repository<CustomerActivity>().AddAsync(activity, ct);
    }
}
