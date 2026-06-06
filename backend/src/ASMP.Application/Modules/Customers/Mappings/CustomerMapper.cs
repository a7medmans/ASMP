using System.Linq.Expressions;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Domain.Customers;

namespace ASMP.Application.Modules.Customers.Mappings;

internal static class CustomerMapper
{
    public static Expression<Func<Customer, CustomerListItemDto>> ToListItemExpression => c =>
        new CustomerListItemDto(
            c.Id, c.PublicId, c.Type, c.DisplayName, c.DisplayNameAr,
            c.Email, c.Phone, c.Balance, c.CreditLimit, c.CreatedAt);

    public static CustomerDetailDto ToDetail(Customer c) => new(
        c.Id, c.PublicId, c.Type, c.DisplayName, c.DisplayNameAr,
        c.Email, c.Phone, c.TaxNumber, c.Notes,
        c.CreditLimit, c.Balance, c.CreatedAt, c.UpdatedAt);
}
