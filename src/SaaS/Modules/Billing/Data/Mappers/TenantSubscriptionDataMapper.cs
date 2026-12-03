using SaaS.Modules.Billing.Data.Entities;

namespace SaaS.Modules.Billing.Data.Mappers;

public static class TenantSubscriptionDataMapper
{
    public static TenantSubscription ToModel(TenantSubscriptionEntity entity) => new(
        entity.Id, entity.TenantId,
        Enum.TryParse<SubscriptionProvider>(entity.Provider, true, out var provider) ? provider : SubscriptionProvider.Local,
        entity.ExternalCustomerId, entity.ExternalSubscriptionId, entity.PlanCode,
        Enum.TryParse<TenantSubscriptionStatus>(entity.Status, true, out var status) ? status : TenantSubscriptionStatus.Canceled,
        entity.CurrentPeriodStartUtc, entity.CurrentPeriodEndUtc, entity.CancelAtPeriodEnd,
        entity.CreatedAtUtc, entity.UpdatedAtUtc);

    public static TenantSubscriptionEntity ToEntity(TenantSubscription model)
    {
        model.Validate();
        return new TenantSubscriptionEntity
        {
            Id = model.Id, TenantId = model.TenantId, Provider = model.Provider.ToString(),
            ExternalCustomerId = model.ExternalCustomerId, ExternalSubscriptionId = model.ExternalSubscriptionId,
            PlanCode = model.PlanCode, Status = model.Status.ToString(),
            CurrentPeriodStartUtc = model.CurrentPeriodStartUtc, CurrentPeriodEndUtc = model.CurrentPeriodEndUtc,
            CancelAtPeriodEnd = model.CancelAtPeriodEnd, CreatedAtUtc = model.CreatedAtUtc, UpdatedAtUtc = model.UpdatedAtUtc
        };
    }

    public static void ApplyMutable(TenantSubscription model, TenantSubscriptionEntity entity)
    {
        entity.ExternalCustomerId = model.ExternalCustomerId; entity.ExternalSubscriptionId = model.ExternalSubscriptionId;
        entity.PlanCode = model.PlanCode; entity.Status = model.Status.ToString();
        entity.CurrentPeriodStartUtc = model.CurrentPeriodStartUtc; entity.CurrentPeriodEndUtc = model.CurrentPeriodEndUtc;
        entity.CancelAtPeriodEnd = model.CancelAtPeriodEnd; entity.UpdatedAtUtc = model.UpdatedAtUtc;
    }
}
