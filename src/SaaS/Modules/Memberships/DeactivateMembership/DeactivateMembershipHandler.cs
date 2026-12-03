using Ardalis.Result;
using MediatR;
using SaaS.Modules.Memberships.Services;

namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed class DeactivateMembershipHandler(
    MembershipMutationContextService mutationContext,
    IMembershipRepository membershipRepository)
    : IRequestHandler<DeactivateMembershipCommand, Result<Membership>>
{
    public async Task<Result<Membership>> Handle(
        DeactivateMembershipCommand request,
        CancellationToken cancellationToken)
    {
        var actor = await mutationContext.GetRequiredAsync(
            MembershipOperation.Deactivate, request.TenantId, cancellationToken);
        if (!actor.IsSuccess)
        {
            return MembershipMutationContextService.MapFailure<Membership>(actor);
        }

        return await membershipRepository.DeactivateAsync(new DeactivateMembershipMutation(
            request.TenantId,
            request.MembershipId,
            request.ExpectedVersion,
            NormalizeReason(request.Reason),
            actor.Value), cancellationToken);
    }

    private static string? NormalizeReason(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
}
