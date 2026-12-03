using Ardalis.Result;
using MediatR;
using SaaS.Modules.Memberships.Services;

namespace SaaS.Modules.Memberships.AddMembership;

public sealed class AddMembershipHandler(
    MembershipMutationContextService mutationContext,
    IMembershipRepository membershipRepository)
    : IRequestHandler<AddMembershipCommand, Result<Membership>>
{
    public async Task<Result<Membership>> Handle(
        AddMembershipCommand request,
        CancellationToken cancellationToken)
    {
        var actor = await mutationContext.GetRequiredAsync(
            MembershipOperation.Add, request.TenantId, cancellationToken);
        if (!actor.IsSuccess)
        {
            return MembershipMutationContextService.MapFailure<Membership>(actor);
        }

        return await membershipRepository.AddAsync(new AddMembershipMutation(
            request.TenantId,
            request.Email.Trim(),
            request.Role,
            NormalizeReason(request.Reason),
            actor.Value), cancellationToken);
    }

    private static string? NormalizeReason(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
}
