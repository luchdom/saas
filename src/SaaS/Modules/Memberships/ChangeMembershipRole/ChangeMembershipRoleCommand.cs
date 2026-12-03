using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed record ChangeMembershipRoleCommand(
    Guid TenantId,
    Guid MembershipId,
    MembershipRole Role,
    long ExpectedVersion,
    string? Reason) : IRequest<Result<Membership>>;
