using Ardalis.Result;
using Microsoft.AspNetCore.Http;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.AddMembership;
using SaaS.Modules.Memberships.ChangeMembershipRole;
using SaaS.Modules.Memberships.ListMemberships;
using SaaS.Modules.Memberships.Services;

namespace SaaS.Behavioral.Tests;

public sealed class MembershipAuthorizationTests
{
    private static readonly MembershipAccount UserActor =
        new("actor", "actor@example.test", "Actor", PlatformRole.User, true);

    [Theory]
    [InlineData(MembershipRole.Owner, MembershipOperation.Add, null, MembershipRole.Owner, true)]
    [InlineData(MembershipRole.Owner, MembershipOperation.ChangeRole, MembershipRole.Owner, MembershipRole.Admin, true)]
    [InlineData(MembershipRole.Owner, MembershipOperation.Deactivate, MembershipRole.Admin, null, true)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Add, null, MembershipRole.Member, true)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Add, MembershipRole.Member, MembershipRole.Member, true)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Add, MembershipRole.Admin, MembershipRole.Member, false)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Add, MembershipRole.Owner, MembershipRole.Member, false)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Add, null, MembershipRole.Admin, false)]
    [InlineData(MembershipRole.Admin, MembershipOperation.ChangeRole, MembershipRole.Member, MembershipRole.Admin, false)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Deactivate, MembershipRole.Member, null, true)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Deactivate, MembershipRole.Owner, null, false)]
    [InlineData(MembershipRole.Member, MembershipOperation.Add, null, MembershipRole.Member, false)]
    [InlineData(MembershipRole.Member, MembershipOperation.ChangeRole, MembershipRole.Member, MembershipRole.Admin, false)]
    [InlineData(MembershipRole.Member, MembershipOperation.Deactivate, MembershipRole.Member, null, false)]
    public void Tenant_Role_Matrix_Fails_Closed(
        MembershipRole actorRole,
        MembershipOperation operation,
        MembershipRole? targetRole,
        MembershipRole? requestedRole,
        bool expected)
    {
        var allowed = MembershipAuthorization.CanMutate(
            new PlatformAuthorizationService(),
            UserActor,
            actorRole,
            operation,
            targetRole,
            requestedRole);

        Assert.Equal(expected, allowed);
    }

    [Theory]
    [InlineData(MembershipOperation.Add, MembershipRole.Owner)]
    [InlineData(MembershipOperation.ChangeRole, MembershipRole.Admin)]
    [InlineData(MembershipOperation.Deactivate, null)]
    public void Platform_Admin_Requires_The_Explicit_Permission(
        MembershipOperation operation,
        MembershipRole? requestedRole)
    {
        var actor = UserActor with { PlatformRole = PlatformRole.Admin };
        Assert.True(MembershipAuthorization.CanMutate(
            new PlatformAuthorizationService(), actor, null, operation, MembershipRole.Member, requestedRole));
        Assert.False(MembershipAuthorization.CanMutate(
            new DenyPlatformAuthorizationService(), actor, null, operation, MembershipRole.Member, requestedRole));
    }

    [Theory]
    [InlineData(null, MembershipRole.Member, true)]
    [InlineData(MembershipRole.Member, MembershipRole.Member, true)]
    [InlineData(MembershipRole.Admin, MembershipRole.Member, false)]
    [InlineData(MembershipRole.Owner, MembershipRole.Member, false)]
    public void Platform_Admin_Without_ManageRoles_Cannot_Rewrite_Stored_Roles(
        MembershipRole? targetRole,
        MembershipRole requestedRole,
        bool expected)
    {
        var actor = UserActor with { PlatformRole = PlatformRole.Admin };

        Assert.Equal(expected, MembershipAuthorization.CanMutate(
            new ManageUsersOnlyPlatformAuthorizationService(), actor, null,
            MembershipOperation.Add, targetRole, requestedRole));
    }

    [Fact]
    public void Membership_Validators_Reject_Numeric_Enum_Strings()
    {
        var tenantId = Guid.NewGuid();
        var add = new AddMembershipValidator().Validate(new AddMembershipRequest
        {
            TenantId = tenantId,
            Email = "target@example.test",
            Role = "1"
        });
        var change = new ChangeMembershipRoleValidator().Validate(new ChangeMembershipRoleRequest
        {
            TenantId = tenantId,
            MembershipId = Guid.NewGuid(),
            Role = "2",
            ExpectedVersion = 1
        });
        var list = new ListMembershipsValidator().Validate(new ListMembershipsRequest
        {
            TenantId = tenantId,
            Status = "1"
        });

        Assert.False(add.IsValid);
        Assert.False(change.IsValid);
        Assert.False(list.IsValid);
    }

    [Theory]
    [InlineData(PlatformRole.Support)]
    [InlineData((PlatformRole)999)]
    public void Support_And_Unknown_Platform_Roles_Cannot_Mutate(PlatformRole role)
    {
        var actor = UserActor with { PlatformRole = role };
        Assert.False(MembershipAuthorization.CanMutate(
            new PlatformAuthorizationService(), actor, MembershipRole.Owner,
            MembershipOperation.Add, null, MembershipRole.Member));
    }

    [Theory]
    [InlineData(MembershipRole.Owner, MembershipOperation.ChangeRole, true)]
    [InlineData(MembershipRole.Owner, MembershipOperation.Deactivate, true)]
    [InlineData(MembershipRole.Admin, MembershipOperation.ChangeRole, false)]
    [InlineData(MembershipRole.Admin, MembershipOperation.Deactivate, true)]
    [InlineData(MembershipRole.Member, MembershipOperation.ChangeRole, false)]
    [InlineData(MembershipRole.Member, MembershipOperation.Deactivate, false)]
    public void Unauthorized_Actors_Cannot_Probe_Membership_Targets(
        MembershipRole actorRole,
        MembershipOperation operation,
        bool expected)
    {
        Assert.Equal(expected, MembershipAuthorization.CanInspectTarget(
            new PlatformAuthorizationService(), UserActor, actorRole, operation));
    }

    [Fact]
    public async Task Assisted_And_Cross_Tenant_Contexts_Are_Denied_And_Audited()
    {
        var tenantId = Guid.NewGuid();
        var repository = new CapturingMembershipRepository();
        var httpContext = new DefaultHttpContext { TraceIdentifier = "membership-test-correlation" };
        var assisted = new PlatformAccessContext(
            "support", "target", PlatformRole.Support, PlatformRole.User, Guid.NewGuid(), tenantId);
        var service = new MembershipMutationContextService(
            new FixedTenantContextAccessor(tenantId),
            new FixedPlatformAccessAccessor(assisted),
            repository,
            new HttpContextAccessor { HttpContext = httpContext });

        var result = await service.GetRequiredAsync(MembershipOperation.Add, tenantId, CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        var denied = Assert.Single(repository.DeniedAudits);
        Assert.Equal("assisted_access_forbidden", denied.ReasonCode);
        Assert.True(denied.Actor.IsAssisted);
        Assert.Equal("membership-test-correlation", denied.Actor.CorrelationId);

        repository.DeniedAudits.Clear();
        service = new MembershipMutationContextService(
            new FixedTenantContextAccessor(tenantId),
            new FixedPlatformAccessAccessor(new PlatformAccessContext("owner", PlatformRole.User)),
            repository,
            new HttpContextAccessor { HttpContext = httpContext });
        result = await service.GetRequiredAsync(MembershipOperation.Deactivate, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal("tenant_context_mismatch", Assert.Single(repository.DeniedAudits).ReasonCode);
    }

    [Fact]
    public void Membership_Audit_Requires_Target_Metadata_And_Safe_Reasons()
    {
        var valid = new AuditEvent(
            Guid.NewGuid(), "owner", "target", Guid.NewGuid(), AuditActions.MembershipRoleChanged,
            AuditOutcome.Succeeded, "correlation", DateTimeOffset.UtcNow,
            Reason: "approved-by-owner", TargetMembershipId: Guid.NewGuid(),
            OldRole: MembershipRole.Member.ToString(), NewRole: MembershipRole.Admin.ToString());
        valid.Validate();

        var unsafeReason = valid with { Reason = "token=secret", Outcome = AuditOutcome.Denied };
        Assert.Throws<ArgumentException>(unsafeReason.Validate);
        var missingTarget = valid with { TargetMembershipId = null };
        Assert.Throws<ArgumentException>(missingTarget.Validate);
    }

    private sealed class DenyPlatformAuthorizationService : IPlatformAuthorizationService
    {
        public PlatformPermissionSnapshot GetPermissions(PlatformRole role) =>
            new(role, false, false, false, false);

        public bool HasAccess(PlatformRole role, PlatformAccessRequirement requirement) => false;

        public bool HasAccess(PlatformAccessContext context, PlatformAccessRequirement requirement) => false;
    }

    private sealed class ManageUsersOnlyPlatformAuthorizationService : IPlatformAuthorizationService
    {
        public PlatformPermissionSnapshot GetPermissions(PlatformRole role) =>
            new(role, false, true, false, false);

        public bool HasAccess(PlatformRole role, PlatformAccessRequirement requirement) =>
            role is PlatformRole.Admin && requirement is PlatformAccessRequirement.ManageUsers;

        public bool HasAccess(PlatformAccessContext context, PlatformAccessRequirement requirement) =>
            HasAccess(context.ActorRole, requirement);
    }

    private sealed class FixedTenantContextAccessor(Guid tenantId) : ITenantContextAccessor
    {
        public Result<Guid> GetRequiredTenantId() => Result<Guid>.Success(tenantId);
    }

    private sealed class FixedPlatformAccessAccessor(PlatformAccessContext context) : IPlatformAccessAccessor
    {
        public PlatformAccessContext? Current => context;
    }

    private sealed class CapturingMembershipRepository : IMembershipRepository
    {
        public List<DeniedAudit> DeniedAudits { get; } = [];

        public Task WriteDeniedAuditAsync(
            MembershipOperation operation,
            Guid tenantId,
            MembershipActor actor,
            string reasonCode,
            Guid? membershipId,
            string? targetUserId,
            MembershipRole? oldRole,
            MembershipRole? newRole,
            CancellationToken cancellationToken)
        {
            DeniedAudits.Add(new DeniedAudit(operation, tenantId, actor, reasonCode));
            return Task.CompletedTask;
        }

        public Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken) =>
            Task.FromResult<Membership?>(null);

        public Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Membership>>([]);

        public Task<IReadOnlyList<string>> ListUserIdsAsync(
            Guid tenantId, MembershipStatus status, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        public Task<MembershipPage> ListAsync(
            Guid tenantId, MembershipStatus status, IReadOnlyCollection<string>? accountUserIds,
            int page, int pageSize, CancellationToken cancellationToken) =>
            Task.FromResult(new MembershipPage([], page, pageSize, 0));

        public Task<Result<Membership>> AddAsync(AddMembershipMutation mutation, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<Membership>> ChangeRoleAsync(
            ChangeMembershipRoleMutation mutation, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<Membership>> DeactivateAsync(
            DeactivateMembershipMutation mutation, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed record DeniedAudit(
        MembershipOperation Operation,
        Guid TenantId,
        MembershipActor Actor,
        string ReasonCode);
}
