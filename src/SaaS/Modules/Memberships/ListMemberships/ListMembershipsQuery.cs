using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Memberships.ListMemberships;

public sealed record ListMembershipsQuery(
    Guid TenantId,
    int Page,
    int PageSize,
    string? Search,
    MembershipStatus Status) : IRequest<Result<MembershipListPage>>;
