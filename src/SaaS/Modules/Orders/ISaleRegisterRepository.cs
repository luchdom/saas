using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Orders.ApplySaleDraft;

namespace SaaS.Modules.Orders;

internal interface ISaleRegisterRepository
{
    Task<SaleRegister> GetAsync(Guid tenantId, Guid registerId, CancellationToken cancellationToken);

    Task<Result<SaleRegisterView>> ApplyAsync(
        PersonDirectoryActor actor,
        Guid registerId,
        ApplySaleDraftCommand command,
        Func<SaleRegister, CancellationToken, Task<Result<SaleRegisterChange>>> edit,
        Func<SaleRegister, CancellationToken, Task<SaleRegisterView>> read,
        CancellationToken cancellationToken);
}
