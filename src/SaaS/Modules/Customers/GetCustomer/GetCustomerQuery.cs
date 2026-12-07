using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.GetCustomer;

internal sealed record GetCustomerQuery(Guid Id) : IRequest<Result<Customer>>;
