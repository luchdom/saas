using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.GetCustomerPickerEntry;

internal sealed class GetCustomerPickerEntryHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<GetCustomerPickerEntryQuery, Result<CustomerPickerEntry>>
{
    public async Task<Result<CustomerPickerEntry>> Handle(GetCustomerPickerEntryQuery query, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<CustomerPickerEntry>(actor);
        var customer = await repository.GetPickerAsync(actor.Value.TenantId, query.Id, cancellationToken);
        return customer is null ? Result<CustomerPickerEntry>.NotFound() : Result<CustomerPickerEntry>.Success(customer);
    }
}
