using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.GetCustomer;

internal sealed class GetCustomerHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<GetCustomerQuery, Result<Customer>>
{
    public async Task<Result<Customer>> Handle(GetCustomerQuery query, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<Customer>(actor);
        var customer = await repository.GetAsync(actor.Value.TenantId, query.Id, cancellationToken);
        return customer is null ? Result<Customer>.NotFound() : Result<Customer>.Success(customer);
    }
}
