using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.CreateCustomer;

internal sealed record CreateCustomerCommand(Guid RequestId, string? FullName, string? Email, string? Phone,
    string? AvatarColor, string? Tag) : IRequest<Result<Customer>>
{
    public override string ToString() => GetType().ToString();
}
