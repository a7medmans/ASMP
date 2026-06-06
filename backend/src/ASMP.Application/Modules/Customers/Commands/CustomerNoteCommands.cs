using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Application.Modules.Customers.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;

namespace ASMP.Application.Modules.Customers.Commands;

public sealed record AddCustomerNoteCommand(long CustomerId, CreateCustomerNoteRequest Request, long? UserId)
    : ICommand<Result<CustomerNoteDto>>;

internal sealed class AddCustomerNoteCommandHandler(IUnitOfWork uow)
    : ICommandHandler<AddCustomerNoteCommand, Result<CustomerNoteDto>>
{
    public async Task<Result<CustomerNoteDto>> HandleAsync(AddCustomerNoteCommand command, CancellationToken ct)
    {
        var customer = await uow.Repository<Customer>().GetByIdAsync(command.CustomerId, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        if (string.IsNullOrWhiteSpace(command.Request.Content))
            return Error.Validation("Note.ContentRequired", "محتوى الملاحظة مطلوب");

        var note = CustomerNote.Create(command.CustomerId, command.Request.Content, command.Request.IsPinned, command.UserId);
        await uow.Repository<CustomerNote>().AddAsync(note, ct);
        await CustomerActivityWriter.RecordAsync(
            uow, command.CustomerId, CustomerActivityType.NoteAdded,
            "تمت إضافة ملاحظة جديدة", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        return new CustomerNoteDto(note.Id, note.CustomerId, note.Content, note.IsPinned, note.CreatedAt, note.CreatedBy, note.UpdatedAt);
    }
}

public sealed record UpdateCustomerNoteCommand(long CustomerId, long NoteId, UpdateCustomerNoteRequest Request, long? UserId)
    : ICommand<Result<CustomerNoteDto>>;

internal sealed class UpdateCustomerNoteCommandHandler(IUnitOfWork uow)
    : ICommandHandler<UpdateCustomerNoteCommand, Result<CustomerNoteDto>>
{
    public async Task<Result<CustomerNoteDto>> HandleAsync(UpdateCustomerNoteCommand command, CancellationToken ct)
    {
        var note = await uow.Repository<CustomerNote>().GetByIdAsync(command.NoteId, ct);
        if (note is null || note.CustomerId != command.CustomerId)
            return Error.NotFound("Note.NotFound", "الملاحظة غير موجودة");

        if (string.IsNullOrWhiteSpace(command.Request.Content))
            return Error.Validation("Note.ContentRequired", "محتوى الملاحظة مطلوب");

        note.Update(command.Request.Content, command.Request.IsPinned, command.UserId);
        uow.Repository<CustomerNote>().Update(note);
        await CustomerActivityWriter.RecordAsync(
            uow, command.CustomerId, CustomerActivityType.NoteUpdated,
            "تم تحديث ملاحظة", command.UserId, ct);
        await uow.SaveChangesAsync(ct);

        return new CustomerNoteDto(note.Id, note.CustomerId, note.Content, note.IsPinned, note.CreatedAt, note.CreatedBy, note.UpdatedAt);
    }
}

public sealed record DeleteCustomerNoteCommand(long CustomerId, long NoteId, long? UserId)
    : ICommand<Result>;

internal sealed class DeleteCustomerNoteCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteCustomerNoteCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteCustomerNoteCommand command, CancellationToken ct)
    {
        var note = await uow.Repository<CustomerNote>().GetByIdAsync(command.NoteId, ct);
        if (note is null || note.CustomerId != command.CustomerId)
            return Error.NotFound("Note.NotFound", "الملاحظة غير موجودة");

        note.SoftDelete(command.UserId);
        uow.Repository<CustomerNote>().Update(note);
        await CustomerActivityWriter.RecordAsync(
            uow, command.CustomerId, CustomerActivityType.NoteDeleted,
            "تم حذف ملاحظة", command.UserId, ct);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
