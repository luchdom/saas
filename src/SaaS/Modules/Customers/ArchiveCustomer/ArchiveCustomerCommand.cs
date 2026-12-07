using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ArchiveCustomer;

internal sealed record ArchiveCustomerCommand(Guid Id, long ExpectedVersion) : IRequest<Result<Customer>>;
