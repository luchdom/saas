using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Orders.ApplySaleDraft;
using SaaS.Modules.Orders.Services;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Orders.GetSaleRegister;

internal sealed class GetSaleRegisterHandler(
    PeopleDirectoryAccess access,
    IPosShopReader shops,
    ISaleRegisterRepository registers,
    SalePeopleReader people) : IRequestHandler<GetSaleRegisterQuery, Result<SaleRegisterView>>
{
    public async Task<Result<SaleRegisterView>> Handle(GetSaleRegisterQuery query, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<SaleRegisterView>(actor);

        var shop = await shops.GetAsync(actor.Value.TenantId, cancellationToken);
        if (shop is null)
            return SaleDraftRules.Invalid<SaleRegisterView>("register", "Ask a shop manager to set up a register for this location.");

        var register = await registers.GetAsync(actor.Value.TenantId, shop.RegisterId, cancellationToken);
        return Result<SaleRegisterView>.Success(await people.ProjectAsync(actor.Value.TenantId, register, cancellationToken));
    }
}
