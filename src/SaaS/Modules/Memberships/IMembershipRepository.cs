using Ardalis.Result;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Memberships;

public enum MembershipOperation
{
    Add = 1,
    ChangeRole = 2,
    Deactivate = 3
}

public interface IMembershipRepository
{
    Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ListUserIdsAsync(
        Guid tenantId,
        MembershipStatus status,
        int limit,
        CancellationToken cancellationToken);
    Task<MembershipPage> ListAsync(
        Guid tenantId,
        MembershipStatus status,
        IReadOnlyCollection<string>? accountUserIds,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
    Task<Result<Membership>> AddAsync(AddMembershipMutation mutation, CancellationToken cancellationToken);
    Task<Result<Membership>> ChangeRoleAsync(ChangeMembershipRoleMutation mutation, CancellationToken cancellationToken);
    Task<Result<Membership>> DeactivateAsync(DeactivateMembershipMutation mutation, CancellationToken cancellationToken);
    Task WriteDeniedAuditAsync(
        MembershipOperation operation,
        Guid tenantId,
        MembershipActor actor,
        string reasonCode,
        Guid? membershipId,
        string? targetUserId,
        MembershipRole? oldRole,
        MembershipRole? newRole,
        CancellationToken cancellationToken);
}

public interface IMembershipAccountReader
{
    Task LockAuthorityAsync(
        SharedRelationalTransaction transaction,
        CancellationToken cancellationToken);
    Task<MembershipAccount?> GetByIdAsync(
        string userId,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken);
    Task<MembershipAccount?> GetByEmailAsync(
        string email,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken);
    Task<MembershipAccountSearchResult> SearchUserIdsAsync(
        IReadOnlyCollection<string> tenantUserIds,
        string search,
        int limit,
        CancellationToken cancellationToken);
}

public interface IMembershipTenantReader
{
    Task<MembershipTenant?> GetAsync(
        Guid tenantId,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken);
}
