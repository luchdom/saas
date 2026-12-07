using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ListCustomers;

internal sealed class ListCustomersHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<ListCustomersQuery, Result<CustomerPage<Customer>>>
{
    public async Task<Result<CustomerPage<Customer>>> Handle(ListCustomersQuery query, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<CustomerPage<Customer>>(actor);
        var search = CustomerSearch.Validate(query.Search, query.Page, query.PageSize);
        if (!search.IsSuccess)
            return Result<CustomerPage<Customer>>.Invalid(search.ValidationErrors);

        var page = await repository.ListAsync(actor.Value.TenantId, search.Value, cancellationToken);
        return Result<CustomerPage<Customer>>.Success(page);
    }
}
