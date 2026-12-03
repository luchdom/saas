using Ardalis.Result;
using MediatR;
using SaaS.Modules.Audit.ListAssistedAccessAuditHistory;
using SaaS.Modules.Audit.Services;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Audit.GetAssistedAccessAuditHistoryDetail;

public sealed class GetAssistedAccessAuditHistoryDetailHandler(
    IAssistedAccessAuditAuthorizationService authorization,
    IAssistedAccessAuditHistoryStore auditStore,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository)
    : IRequestHandler<GetAssistedAccessAuditHistoryDetailQuery, Result<AssistedAccessAuditHistoryDetailResponse>>
{
    public async Task<Result<AssistedAccessAuditHistoryDetailResponse>> Handle(
        GetAssistedAccessAuditHistoryDetailQuery query, CancellationToken cancellationToken)
    {
        if (query.RecordId == Guid.Empty) return Result<AssistedAccessAuditHistoryDetailResponse>.Forbidden();
        var authorized = await authorization.AuthorizeAsync(cancellationToken);
        if (!authorized.IsSuccess)
            return authorized.Status == ResultStatus.Unauthorized
                ? Result<AssistedAccessAuditHistoryDetailResponse>.Unauthorized()
                : authorized.Status == ResultStatus.Invalid
                    ? Result<AssistedAccessAuditHistoryDetailResponse>.Invalid(authorized.ValidationErrors)
                    : Result<AssistedAccessAuditHistoryDetailResponse>.Forbidden();
        var session = await auditStore.GetHistoryRecordAsync(query.RecordId,
            authorized.Value.ActorUserId, authorized.Value.TenantId, cancellationToken);
        if (session is null || !AssistedAccessAuditLifecycle.TryGetOutcome(session, out var outcome, out var revoked))
            return Result<AssistedAccessAuditHistoryDetailResponse>.Forbidden();
        var root = session.Requested;
        var accounts = (await accountReader.ListByIdsAsync(
            [root.ActorUserId!, root.TargetUserId!], cancellationToken))
            .ToDictionary(item => item.User.Id, StringComparer.Ordinal);
        var tenant = await tenantRepository.GetByIdAsync(root.TenantId!.Value, cancellationToken);
        var membership = await membershipRepository.GetAsync(root.TenantId.Value, root.TargetUserId!, cancellationToken);
        var timeline = session.Lifecycle.OrderBy(item => item.OccurredAtUtc).ThenBy(item => item.Id)
            .Select(item => new AssistedAccessAuditTimelineResponse(Label(item.Action, revoked), item.OccurredAtUtc)).ToList();
        return Result<AssistedAccessAuditHistoryDetailResponse>.Success(new(root.Id,
            ListAssistedAccessAuditHistoryHandler.Identity(accounts, root.ActorUserId!, true),
            ListAssistedAccessAuditHistoryHandler.Identity(accounts, root.TargetUserId!, false, membership),
            tenant?.Status is TenantStatus.Active ? new(tenant.Name) : new("Unavailable business"),
            outcome.ToString(), root.Reason!, root.OccurredAtUtc, root.ExpiresAtUtc!.Value,
            session.Lifecycle.LastOrDefault(item => AuditActions.IsAssistedTerminal(item.Action))?.OccurredAtUtc, timeline));
    }

    private static string Label(string action, bool revoked) => action switch
    {
        AuditActions.AssistedAccessRequested => "Access requested",
        AuditActions.AssistedAccessStarted => "Access started",
        AuditActions.AssistedAccessDenied when revoked => "Access revoked after start",
        AuditActions.AssistedAccessDenied => "Access denied",
        AuditActions.AssistedAccessExpired => "Access expired",
        AuditActions.AssistedAccessEnded => "Access ended",
        _ => "Unavailable event"
    };
}
