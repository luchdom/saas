using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Memberships.AddMembership;

public sealed record AddMembershipCommand(
    Guid TenantId,
    string Email,
    MembershipRole Role,
    string? Reason) : IRequest<Result<Membership>>;
