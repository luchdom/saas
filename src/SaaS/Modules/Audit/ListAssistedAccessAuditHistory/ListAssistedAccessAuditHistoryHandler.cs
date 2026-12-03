using Ardalis.Result;
using MediatR;
using SaaS.Modules.Audit.Services;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed class ListAssistedAccessAuditHistoryHandler(
    IAssistedAccessAuditAuthorizationService authorization,
    IAssistedAccessAuditHistoryStore auditStore,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ListAssistedAccessAuditHistoryQuery, Result<AssistedAccessAuditHistoryResponse>>
{
    public async Task<Result<AssistedAccessAuditHistoryResponse>> Handle(
        ListAssistedAccessAuditHistoryQuery query, CancellationToken cancellationToken)
    {
        var authorized = await authorization.AuthorizeAsync(cancellationToken);
        if (!authorized.IsSuccess) return MapFailure(authorized);
        var request = query.Request; var now = timeProvider.GetUtcNow();
        var from = request.FromUtc ?? now.AddDays(-30); var to = request.ToUtc ?? now;
        var snapshot = request.SnapshotUtc ?? now;
        if (from.Offset != TimeSpan.Zero || to.Offset != TimeSpan.Zero || snapshot.Offset != TimeSpan.Zero ||
            from >= to || to > now || to - from > TimeSpan.FromDays(90) || snapshot < from || snapshot > now ||
            request.Page is < 1 or > 100 || request.PageSize is < 1 or > 50)
            return Invalid("History", "Use a valid UTC range of at most 90 days and bounded navigation values.");
        AssistedAccessAuditOutcome? outcome = null;
        if (request.Outcome is not null)
        {
            if (!Enum.TryParse<AssistedAccessAuditOutcome>(request.Outcome, true, out var parsed))
                return Invalid("Outcome", "Choose a supported assisted-access outcome.");
            outcome = parsed;
        }

        var scope = authorized.Value;
        var seeds = await auditStore.GetHistoryFilterSeedsAsync(
            from, to, snapshot, scope.ActorUserId, scope.TenantId, cancellationToken);
        string? actorId = scope.ActorUserId; string? targetId = null; Guid? tenantId = scope.TenantId;
        if (!ResolveKeys(request, seeds, scope, ref actorId, ref targetId, ref tenantId))
            return Result<AssistedAccessAuditHistoryResponse>.Forbidden();
        var page = await auditStore.GetHistoryPageAsync(new(from, to, snapshot, actorId, targetId,
            tenantId, outcome, request.Page, request.PageSize), cancellationToken);
        var canonical = page.Items.Select(item =>
            (item, valid: AssistedAccessAuditLifecycle.TryGetOutcome(item, out var status, out _), status))
            .Where(item => item.valid).ToList();
        var optionIds = seeds.Select(item => item.ActorUserId).Distinct(StringComparer.Ordinal).Take(100)
            .Concat(seeds.Select(item => item.TargetUserId).Distinct(StringComparer.Ordinal).Take(100));
        var identityIds = canonical.SelectMany(item => new[] {
                item.item.Requested.ActorUserId!, item.item.Requested.TargetUserId! })
            .Concat(optionIds).Distinct(StringComparer.Ordinal).ToArray();
        var accounts = (await accountReader.ListByIdsAsync(identityIds, cancellationToken))
            .ToDictionary(item => item.User.Id, StringComparer.Ordinal);
        var tenants = (await tenantRepository.ListAsync(cancellationToken)).ToDictionary(item => item.Id);
        var items = new List<AssistedAccessAuditHistoryItemResponse>();
        foreach (var (session, _, status) in canonical)
        {
            var root = session.Requested;
            var membership = await membershipRepository.GetAsync(root.TenantId!.Value, root.TargetUserId!, cancellationToken);
            var terminal = session.Lifecycle.LastOrDefault(item => AuditActions.IsAssistedTerminal(item.Action));
            items.Add(new(root.Id, Identity(accounts, root.ActorUserId!, true),
                Identity(accounts, root.TargetUserId!, false, membership),
                Tenant(tenants, root.TenantId.Value), status.ToString(), root.OccurredAtUtc,
                root.ExpiresAtUtc!.Value, terminal?.OccurredAtUtc));
        }
        var maxPage = Math.Min(100, Math.Max(1, (int)Math.Ceiling(page.TotalCount / (double)request.PageSize)));
        return Result<AssistedAccessAuditHistoryResponse>.Success(new(items,
            scope.IsOperator ? [] : Options(seeds, item => item.ActorUserId, accounts, null),
            Options(seeds, item => item.TargetUserId, accounts, null),
            scope.IsOperator ? TenantOptions(seeds, tenants) : [], request.Page, request.PageSize,
            page.TotalCount, request.Page > 1 ? request.Page - 1 : null,
            request.Page < maxPage ? request.Page + 1 : null, snapshot, scope.IsOperator));
    }

    private static bool ResolveKeys(ListAssistedAccessAuditHistoryRequest request,
        IReadOnlyList<AssistedAccessAuditFilterSeed> seeds, AssistedAccessAuditScope scope,
        ref string? actorId, ref string? targetId, ref Guid? tenantId)
    {
        if (scope.IsOperator && request.ActorKey.HasValue) return false;
        if (request.ActorKey.HasValue) { var seed = seeds.FirstOrDefault(item => item.Key == request.ActorKey); if (seed is null) return false; actorId = seed.ActorUserId; }
        if (request.TargetKey.HasValue) { var seed = seeds.FirstOrDefault(item => item.Key == request.TargetKey); if (seed is null) return false; targetId = seed.TargetUserId; }
        if (request.TenantKey.HasValue) { var seed = seeds.FirstOrDefault(item => item.Key == request.TenantKey); if (seed is null || scope.TenantId.HasValue && seed.TenantId != scope.TenantId) return false; tenantId = seed.TenantId; }
        return true;
    }

    private static IReadOnlyList<AssistedAccessAuditFilterOption> Options(
        IEnumerable<AssistedAccessAuditFilterSeed> seeds,
        Func<AssistedAccessAuditFilterSeed, string> key,
        IReadOnlyDictionary<string, AuthAccountAccess> accounts,
        string? fallback) => seeds.GroupBy(key, StringComparer.Ordinal).Take(100)
        .Select(group => new AssistedAccessAuditFilterOption(group.First().Key,
            accounts.TryGetValue(group.Key, out var account) && account.User.Status is AuthAccountStatus.Active
                ? account.User.DisplayName : fallback ?? "Unavailable account")).ToList();
    private static IReadOnlyList<AssistedAccessAuditFilterOption> TenantOptions(
        IEnumerable<AssistedAccessAuditFilterSeed> seeds, IReadOnlyDictionary<Guid, Tenant> tenants) =>
        seeds.GroupBy(item => item.TenantId).Take(100).Select(group => new AssistedAccessAuditFilterOption(
            group.First().Key, tenants.TryGetValue(group.Key, out var tenant) && tenant.Status is TenantStatus.Active
                ? tenant.Name : "Unavailable business")).ToList();
    internal static AssistedAccessAuditIdentityResponse Identity(
        IReadOnlyDictionary<string, AuthAccountAccess> accounts, string userId, bool actor, Membership? membership = null) =>
        accounts.TryGetValue(userId, out var account) && account.User.Status is AuthAccountStatus.Active
            ? new(account.User.DisplayName, actor ? account.PlatformRole?.ToString() ?? "Unavailable role"
                : membership is { Status: MembershipStatus.Active } ? membership.Role.ToString() : "Unavailable role")
            : new("Unavailable account", "Unavailable role");
    internal static AssistedAccessAuditTenantResponse Tenant(
        IReadOnlyDictionary<Guid, Tenant> tenants, Guid tenantId) =>
        tenants.TryGetValue(tenantId, out var tenant) && tenant.Status is TenantStatus.Active
            ? new(tenant.Name) : new("Unavailable business");
    private static Result<AssistedAccessAuditHistoryResponse> Invalid(string identifier, string message) =>
        Result<AssistedAccessAuditHistoryResponse>.Invalid(new ValidationError { Identifier = identifier, ErrorMessage = message });
    private static Result<AssistedAccessAuditHistoryResponse> MapFailure(Result<AssistedAccessAuditScope> result) =>
        result.Status == ResultStatus.Unauthorized ? Result<AssistedAccessAuditHistoryResponse>.Unauthorized()
        : result.Status == ResultStatus.Invalid ? Result<AssistedAccessAuditHistoryResponse>.Invalid(result.ValidationErrors)
        : Result<AssistedAccessAuditHistoryResponse>.Forbidden();
}
