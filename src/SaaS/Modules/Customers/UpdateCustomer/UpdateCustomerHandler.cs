using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.UpdateCustomer;

internal sealed class UpdateCustomerHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<UpdateCustomerCommand, Result<Customer>>
{
    public async Task<Result<Customer>> Handle(UpdateCustomerCommand command, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<Customer>(actor);
        if (command.ExpectedVersion < 1)
            return Result<Customer>.Invalid(CustomerProfileRules.Invalid("expectedVersion", "A client version is required."));

        var details = CustomerProfileRules.Validate(command.FullName, command.Email, command.Phone, command.AvatarColor, command.Tag);
        if (!details.IsSuccess)
            return Result<Customer>.Invalid(details.ValidationErrors);

        return await repository.UpdateAsync(actor.Value, command.Id, command.ExpectedVersion, details.Value, cancellationToken);
    }
}
