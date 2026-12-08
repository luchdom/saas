using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Orders.Services;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Orders.ApplySaleDraft;

internal sealed class ApplySaleDraftHandler(
    PeopleDirectoryAccess access,
    IPosShopReader shops,
    ISaleRegisterRepository registers,
    SaleDraftEditor editor,
    SalePeopleReader people) : IRequestHandler<ApplySaleDraftCommand, Result<SaleRegisterView>>
{
    public async Task<Result<SaleRegisterView>> Handle(ApplySaleDraftCommand command, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<SaleRegisterView>(actor);

        var shop = await shops.GetAsync(actor.Value.TenantId, cancellationToken);
        if (shop is null)
            return SaleDraftRules.Invalid<SaleRegisterView>("register", "Ask a shop manager to set up a register for this location.");

        var validationError = SaleDraftRules.Validate(command, out var operation);
        if (validationError is not null)
            return Result<SaleRegisterView>.Invalid(validationError);

        return await registers.ApplyAsync(actor.Value, shop.RegisterId, command,
            (register, token) => editor.EditAsync(shop, register, operation, command, token),
            (register, token) => people.ProjectAsync(actor.Value.TenantId, register, token),
            cancellationToken);
    }
}
