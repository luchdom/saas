using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ListCustomers;

internal sealed record ListCustomersQuery(string? Search, int Page, int PageSize) : IRequest<Result<CustomerPage<Customer>>>
{
    public override string ToString() => GetType().ToString();
}
