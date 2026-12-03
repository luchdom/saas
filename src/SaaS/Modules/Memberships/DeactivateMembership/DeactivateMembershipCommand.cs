using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed record DeactivateMembershipCommand(
    Guid TenantId,
    Guid MembershipId,
    long ExpectedVersion,
    string? Reason) : IRequest<Result<Membership>>;
