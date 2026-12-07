using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.CreateCustomer;

internal sealed class CreateCustomerHandler(PeopleDirectoryAccess access, ICustomerRepository repository)
    : IRequestHandler<CreateCustomerCommand, Result<Customer>>
{
    public async Task<Result<Customer>> Handle(CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<Customer>(actor);
        if (command.RequestId == Guid.Empty)
            return Result<Customer>.Invalid(CustomerProfileRules.Invalid("requestId", "A client creation request ID is required."));

        var details = CustomerProfileRules.Validate(command.FullName, command.Email, command.Phone, command.AvatarColor, command.Tag);
        if (!details.IsSuccess)
            return Result<Customer>.Invalid(details.ValidationErrors);

        return await repository.CreateAsync(actor.Value, command.RequestId, details.Value, cancellationToken);
    }
}
