using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tenants.GetPosShop;

public sealed class GetPosShopHandler(ITenantAccessService tenantAccess, IPosShopReader shops)
    : IRequestHandler<GetPosShopQuery, Result<PosShop>>
{
    public async Task<Result<PosShop>> Handle(GetPosShopQuery request, CancellationToken cancellationToken)
    {
        var access = await tenantAccess.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
        if (!access.IsSuccess)
        {
            return access.Status switch
            {
                ResultStatus.Invalid => Result<PosShop>.Invalid(access.ValidationErrors),
                ResultStatus.Unauthorized => Result<PosShop>.Unauthorized(),
                ResultStatus.Forbidden => Result<PosShop>.Forbidden(),
                ResultStatus.NotFound => Result<PosShop>.NotFound(),
                _ => Result<PosShop>.Error()
            };
        }

        if (access.Value.TenantRole is null)
        {
            return Result<PosShop>.Forbidden();
        }

        var shop = await shops.GetAsync(access.Value.TenantId, cancellationToken);
        return shop is null ? Result<PosShop>.NotFound() : Result<PosShop>.Success(shop);
    }
}
