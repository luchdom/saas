using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.GetCustomerPickerEntry;

internal sealed record GetCustomerPickerEntryQuery(Guid Id) : IRequest<Result<CustomerPickerEntry>>;
