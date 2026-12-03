namespace SaaS.Modules.Billing;

public enum SubscriptionProvider { Local, Stripe }

public enum TenantSubscriptionStatus { Incomplete, Trialing, Active, PastDue, Paused, Unpaid, Canceled }

public sealed record TenantSubscription(
    Guid Id,
    Guid TenantId,
    SubscriptionProvider Provider,
    string? ExternalCustomerId,
    string? ExternalSubscriptionId,
    string PlanCode,
    TenantSubscriptionStatus Status,
    DateTime? CurrentPeriodStartUtc,
    DateTime? CurrentPeriodEndUtc,
    bool CancelAtPeriodEnd,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public bool IsCurrent => Status != TenantSubscriptionStatus.Canceled;

    public void Validate()
    {
        if (Id == Guid.Empty || TenantId == Guid.Empty || string.IsNullOrWhiteSpace(PlanCode))
            throw new ArgumentException("Subscription ID, tenant ID, and plan code are required.");
        if (CurrentPeriodStartUtc.HasValue != CurrentPeriodEndUtc.HasValue ||
            CurrentPeriodEndUtc <= CurrentPeriodStartUtc)
            throw new ArgumentException("Subscription periods must be paired and end after they start.");
    }
}

public interface ITenantSubscriptionRepository
{
    Task<TenantSubscription?> GetCurrentAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<TenantSubscription?> GetByProviderReferenceAsync(SubscriptionProvider provider, string externalSubscriptionId, CancellationToken cancellationToken);
    Task<TenantSubscription> AddAsync(TenantSubscription subscription, CancellationToken cancellationToken);
    Task<TenantSubscription?> UpdateAsync(Guid tenantId, TenantSubscription subscription, CancellationToken cancellationToken);
}
