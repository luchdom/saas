using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Billing.Data.Mappers;

namespace SaaS.Modules.Billing.Data.Repositories;

public sealed class TenantSubscriptionRepository(BillingDbContext dbContext) : ITenantSubscriptionRepository
{
    public async Task<TenantSubscription?> GetCurrentAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.TenantSubscriptions.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Status != nameof(TenantSubscriptionStatus.Canceled), cancellationToken);
        return entity is null ? null : TenantSubscriptionDataMapper.ToModel(entity);
    }

    public async Task<TenantSubscription?> GetByProviderReferenceAsync(SubscriptionProvider provider, string externalSubscriptionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalSubscriptionId)) throw new ArgumentException("Provider reference is required.", nameof(externalSubscriptionId));
        var entity = await dbContext.TenantSubscriptions.AsNoTracking().SingleOrDefaultAsync(
            x => x.Provider == provider.ToString() && x.ExternalSubscriptionId == externalSubscriptionId, cancellationToken);
        return entity is null ? null : TenantSubscriptionDataMapper.ToModel(entity);
    }

    public async Task<TenantSubscription> AddAsync(TenantSubscription subscription, CancellationToken cancellationToken)
    {
        var entity = TenantSubscriptionDataMapper.ToEntity(subscription);
        dbContext.TenantSubscriptions.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TenantSubscriptionDataMapper.ToModel(entity);
    }

    public async Task<TenantSubscription?> UpdateAsync(Guid tenantId, TenantSubscription subscription, CancellationToken cancellationToken)
    {
        subscription.Validate();
        if (tenantId != subscription.TenantId) return null;
        var entity = await dbContext.TenantSubscriptions.SingleOrDefaultAsync(x => x.Id == subscription.Id && x.TenantId == tenantId, cancellationToken);
        if (entity is null) return null;
        TenantSubscriptionDataMapper.ApplyMutable(subscription, entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TenantSubscriptionDataMapper.ToModel(entity);
    }
}
