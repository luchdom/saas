using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.UpdateCustomer;

internal sealed record UpdateCustomerCommand(Guid Id, long ExpectedVersion, string? FullName, string? Email, string? Phone,
    string? AvatarColor, string? Tag) : IRequest<Result<Customer>>
{
    public override string ToString() => GetType().ToString();
}
