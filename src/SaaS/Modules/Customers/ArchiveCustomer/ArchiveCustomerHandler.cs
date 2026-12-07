using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ArchiveCustomer;

internal sealed class ArchiveCustomerHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<ArchiveCustomerCommand, Result<Customer>>
{
    public async Task<Result<Customer>> Handle(ArchiveCustomerCommand command, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<Customer>(actor);
        if (command.ExpectedVersion < 1)
            return Result<Customer>.Invalid(CustomerProfileRules.Invalid("expectedVersion", "A client version is required."));

        return await repository.ArchiveAsync(actor.Value, command.Id, command.ExpectedVersion, cancellationToken);
    }
}
