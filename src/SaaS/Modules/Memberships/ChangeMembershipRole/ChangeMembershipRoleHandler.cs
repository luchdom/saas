using Ardalis.Result;
using MediatR;
using SaaS.Modules.Memberships.Services;

namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed class ChangeMembershipRoleHandler(
    MembershipMutationContextService mutationContext,
    IMembershipRepository membershipRepository)
    : IRequestHandler<ChangeMembershipRoleCommand, Result<Membership>>
{
    public async Task<Result<Membership>> Handle(
        ChangeMembershipRoleCommand request,
        CancellationToken cancellationToken)
    {
        var actor = await mutationContext.GetRequiredAsync(
            MembershipOperation.ChangeRole, request.TenantId, cancellationToken);
        if (!actor.IsSuccess)
        {
            return MembershipMutationContextService.MapFailure<Membership>(actor);
        }

        return await membershipRepository.ChangeRoleAsync(new ChangeMembershipRoleMutation(
            request.TenantId,
            request.MembershipId,
            request.Role,
            request.ExpectedVersion,
            NormalizeReason(request.Reason),
            actor.Value), cancellationToken);
    }

    private static string? NormalizeReason(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
}
