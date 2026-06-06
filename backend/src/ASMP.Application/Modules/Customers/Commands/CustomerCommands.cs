using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Application.Modules.Customers.Mappings;
using ASMP.Application.Modules.Customers.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;

namespace ASMP.Application.Modules.Customers.Commands;

public sealed record CreateCustomerCommand(CreateCustomerRequest Request, long? UserId)
    : ICommand<Result<CustomerDetailDto>>;

internal sealed class CreateCustomerCommandHandler(IUnitOfWork uow)
    : ICommandHandler<CreateCustomerCommand, Result<CustomerDetailDto>>
{
    public async Task<Result<CustomerDetailDto>> HandleAsync(CreateCustomerCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var result = Customer.Create(
            req.Type, req.DisplayName, req.DisplayNameAr,
            req.Email, req.Phone, req.TaxNumber, req.Notes, req.CreditLimit);

        if (result.IsFailure) return result.Error;

        var customer = result.Value!;
        customer.CreatedBy = command.UserId;
        await uow.Repository<Customer>().AddAsync(customer, ct);
        await uow.SaveChangesAsync(ct);
        await CustomerActivityWriter.RecordAsync(
            uow, customer.Id, CustomerActivityType.Created,
            $"تم إنشاء العميل «{customer.DisplayName}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);
        return CustomerMapper.ToDetail(customer);
    }
}

public sealed record UpdateCustomerCommand(long Id, UpdateCustomerRequest Request, long? UserId)
    : ICommand<Result<CustomerDetailDto>>;

internal sealed class UpdateCustomerCommandHandler(IUnitOfWork uow)
    : ICommandHandler<UpdateCustomerCommand, Result<CustomerDetailDto>>
{
    public async Task<Result<CustomerDetailDto>> HandleAsync(UpdateCustomerCommand command, CancellationToken ct)
    {
        var customer = await uow.Repository<Customer>().GetByIdAsync(command.Id, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var req = command.Request;
        var update = customer.Update(req.DisplayName, req.DisplayNameAr, req.Email,
            req.Phone, req.TaxNumber, req.Notes, req.CreditLimit);
        if (update.IsFailure) return update.Error;

        customer.UpdatedBy = command.UserId;
        uow.Repository<Customer>().Update(customer);
        await CustomerActivityWriter.RecordAsync(
            uow, customer.Id, CustomerActivityType.Updated,
            $"تم تحديث بيانات العميل «{customer.DisplayName}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);
        return CustomerMapper.ToDetail(customer);
    }
}

public sealed record DeleteCustomerCommand(long Id, long? UserId) : ICommand<Result>;

internal sealed class DeleteCustomerCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteCustomerCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteCustomerCommand command, CancellationToken ct)
    {
        var customer = await uow.Repository<Customer>().GetByIdAsync(command.Id, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var name = customer.DisplayName;
        customer.SoftDelete(command.UserId);
        uow.Repository<Customer>().Update(customer);
        await CustomerActivityWriter.RecordAsync(
            uow, customer.Id, CustomerActivityType.Deleted,
            $"تم حذف العميل «{name}»", command.UserId, ct);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
