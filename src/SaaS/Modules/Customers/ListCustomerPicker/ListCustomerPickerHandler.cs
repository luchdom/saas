using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ListCustomerPicker;

internal sealed class ListCustomerPickerHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<ListCustomerPickerQuery, Result<CustomerPage<CustomerPickerEntry>>>
{
    public async Task<Result<CustomerPage<CustomerPickerEntry>>> Handle(ListCustomerPickerQuery query, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<CustomerPage<CustomerPickerEntry>>(actor);
        var search = CustomerSearch.Validate(query.Search, query.Page, query.PageSize);
        if (!search.IsSuccess)
            return Result<CustomerPage<CustomerPickerEntry>>.Invalid(search.ValidationErrors);

        var page = await repository.ListPickerAsync(actor.Value.TenantId, search.Value, cancellationToken);
        return Result<CustomerPage<CustomerPickerEntry>>.Success(page);
    }
}
