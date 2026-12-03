using Ardalis.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Services;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;
using SaaS.Shared.Configuration;

namespace SaaS.Behavioral.Tests;

public sealed class AssistedAccessServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("7d66f372-3122-42f3-94d1-f24313662fad");
    private const string ActorId = "support-user";
    private const string TargetId = "target-user";
    private const string Reason = "Investigate the reported tenant checkout failure";

    [Fact]
    public async Task Start_And_Resolve_Preserve_Actor_And_Cap_Effective_Permissions()
    {
        var fixture = CreateFixture();

        var started = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        var resolved = await fixture.Service.ResolveAsync(started.Value.Id, default);

        Assert.Equal(ResultStatus.Ok, started.Status);
        Assert.Equal(ResultStatus.Ok, resolved.Status);
        Assert.Equal(ActorId, resolved.Value.ActorUserId);
        Assert.Equal(TargetId, resolved.Value.EffectiveUserId);
        Assert.Equal(PlatformRole.Support, resolved.Value.ActorRole);
        Assert.Equal(PlatformRole.User, resolved.Value.EffectiveRole);
        Assert.Equal(TenantId, resolved.Value.AssistedTenantId);
        Assert.True(resolved.Value.IsAssisted);

        var authorization = new PlatformAuthorizationService();
        Assert.False(authorization.HasAccess(resolved.Value, PlatformAccessRequirement.ManageUsers));
        Assert.False(authorization.HasAccess(resolved.Value, PlatformAccessRequirement.ManageRoles));
        Assert.False(authorization.HasAccess(resolved.Value, PlatformAccessRequirement.ManageBilling));
        Assert.False(authorization.HasAccess(resolved.Value, PlatformAccessRequirement.StartAssistedAccess));

        var events = await fixture.Audit.GetAsync(started.Value.Id, default);
        Assert.Equal([AuditActions.AssistedAccessRequested, AuditActions.AssistedAccessStarted],
            events.Select(item => item.Action));
        Assert.All(events, item =>
        {
            Assert.Equal(ActorId, item.ActorUserId);
            Assert.Equal(TargetId, item.TargetUserId);
            Assert.Equal(TenantId, item.TenantId);
            Assert.Equal(Reason, item.Reason);
            Assert.Equal(started.Value.ExpiresAtUtc, item.ExpiresAtUtc);
            Assert.DoesNotContain("token", item.Reason!, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task Admin_Start_And_Status_Preserve_The_Actual_Actor_Role()
    {
        var fixture = CreateFixture(actorRole: PlatformRole.Admin);

        var started = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        var resolved = await fixture.Service.ResolveAsync(started.Value.Id, default);
        var status = await fixture.Service.GetStatusAsync(started.Value.Id, default);

        Assert.Equal(ResultStatus.Ok, started.Status);
        Assert.Equal(ResultStatus.Ok, resolved.Status);
        Assert.Equal(ResultStatus.Ok, status.Status);
        Assert.Equal(PlatformRole.Admin, resolved.Value.ActorRole);
        Assert.Equal(started.Value.Id, status.Value.Id);
        Assert.False(new PlatformAuthorizationService().HasAccess(
            resolved.Value,
            PlatformAccessRequirement.StartAssistedAccess));
    }

    [Fact]
    public async Task Tenant_Access_Uses_Effective_Membership_And_Rejects_Other_Tenants()
    {
        var fixture = CreateFixture();
        var started = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        var resolved = await fixture.Service.ResolveAsync(started.Value.Id, default);
        var tenantAccess = new TenantAccessService(
            new FixedTenantContextAccessor(TenantId),
            fixture.Accessor,
            new PlatformAuthorizationService(),
            fixture.Tenants,
            fixture.Tenants);

        var allowed = await tenantAccess.GetRequiredAsync(TenantAccessRequirement.Write, default);
        Assert.Equal(ResultStatus.Ok, allowed.Status);
        Assert.Equal(TargetId, allowed.Value.UserId);
        Assert.Equal(MembershipRole.Member, allowed.Value.TenantRole);

        var wrongTenant = new TenantAccessService(
            new FixedTenantContextAccessor(Guid.NewGuid()),
            fixture.Accessor,
            new PlatformAuthorizationService(),
            fixture.Tenants,
            fixture.Tenants);
        Assert.Equal(ResultStatus.NotFound,
            (await wrongTenant.GetRequiredAsync(TenantAccessRequirement.Read, default)).Status);
        Assert.Equal(TargetId, resolved.Value.UserId);
    }

    [Theory]
    [InlineData("short", null)]
    [InlineData("password=NeverStoreThis", null)]
    [InlineData("password = NeverStoreThis", null)]
    [InlineData("Bearer\tNeverStoreThis", null)]
    [InlineData("{\"password\":\"NeverStoreThis\"}", null)]
    [InlineData("api key: NeverStoreThis", null)]
    [InlineData(Reason, 16)]
    [InlineData(Reason, 0)]
    public async Task Start_Rejects_Unsafe_Reason_Or_Duration(string reason, int? duration)
    {
        var fixture = CreateFixture();
        var result = await fixture.Service.StartAsync(TenantId, TargetId, reason, duration, default);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(fixture.Audit.Events);
    }

    [Fact]
    public async Task Start_Denies_Ineligible_Target_And_Audits_Requested_Then_Denied()
    {
        var fixture = CreateFixture(targetStatus: AuthAccountStatus.Disabled);
        var result = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal([AuditActions.AssistedAccessRequested, AuditActions.AssistedAccessDenied],
            fixture.Audit.Events.Select(item => item.Action));
    }

    [Fact]
    public async Task Resolve_Expires_And_End_Terminates_Immediately_With_One_Terminal_Event()
    {
        var fixture = CreateFixture();
        var expiring = await fixture.Service.StartAsync(TenantId, TargetId, Reason, 1, default);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(ResultStatus.Forbidden,
            (await fixture.Service.ResolveAsync(expiring.Value.Id, default)).Status);
        Assert.Single(fixture.Audit.Events, item => item.Action == AuditActions.AssistedAccessExpired);

        var second = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        var ended = await Task.WhenAll(
            fixture.Service.EndAsync(second.Value.Id, default),
            fixture.Service.EndAsync(second.Value.Id, default));
        Assert.All(ended, result => Assert.Equal(ResultStatus.Ok, result.Status));
        Assert.Single(fixture.Audit.Events, item =>
            item.AssistedAccessSessionId == second.Value.Id && item.Action == AuditActions.AssistedAccessEnded);
        Assert.Equal(ResultStatus.Forbidden,
            (await fixture.Service.ResolveAsync(second.Value.Id, default)).Status);
    }

    [Fact]
    public async Task Concurrent_Starts_Allow_Only_One_Active_Session()
    {
        var fixture = CreateFixture();
        var results = await Task.WhenAll(
            fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default),
            fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default));

        Assert.Single(results, item => item.Status == ResultStatus.Ok);
        Assert.Single(results, item => item.Status == ResultStatus.Forbidden);
        Assert.Single(fixture.Audit.Events, item => item.Action == AuditActions.AssistedAccessStarted);
        Assert.Single(fixture.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);
    }

    [Fact]
    public async Task Start_Rejects_Nesting_And_Resolve_Rejects_A_Different_Actor()
    {
        var fixture = CreateFixture();
        var started = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        Assert.Equal(ResultStatus.Ok, (await fixture.Service.ResolveAsync(started.Value.Id, default)).Status);

        Assert.Equal(ResultStatus.Forbidden,
            (await fixture.Service.StartAsync(TenantId, "other-user", Reason, null, default)).Status);

        fixture.Accessor.Current = new PlatformAccessContext("different-support", PlatformRole.Support);
        Assert.Equal(ResultStatus.Forbidden,
            (await fixture.Service.ResolveAsync(started.Value.Id, default)).Status);
    }

    [Fact]
    public async Task Actor_Role_Mismatch_Fails_Closed_And_Is_Audited()
    {
        var fixture = CreateFixture(
            actorRole: PlatformRole.Admin,
            storedActorRole: PlatformRole.Support);

        var result = await fixture.Service.StartAsync(TenantId, TargetId, Reason, null, default);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal([AuditActions.AssistedAccessRequested, AuditActions.AssistedAccessDenied],
            fixture.Audit.Events.Select(item => item.Action));
    }

    [Fact]
    public async Task Resolve_Fails_Closed_Once_Eligibility_Changes_With_One_Terminal_Event()
    {
        var disabledTarget = CreateFixture();
        var disabledSession = await disabledTarget.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        disabledTarget.Accounts[TargetId] = Account(TargetId, AuthAccountStatus.Disabled, PlatformRole.User);
        Assert.Equal(ResultStatus.Forbidden,
            (await disabledTarget.Service.ResolveAsync(disabledSession.Value.Id, default)).Status);
        Assert.Equal(ResultStatus.Forbidden,
            (await disabledTarget.Service.ResolveAsync(disabledSession.Value.Id, default)).Status);
        Assert.Single(disabledTarget.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);

        var lockedTarget = CreateFixture();
        var lockedSession = await lockedTarget.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        lockedTarget.Accounts[TargetId] = Account(
            TargetId,
            AuthAccountStatus.Active,
            PlatformRole.User,
            lockedTarget.Clock.Now.AddMinutes(5));
        Assert.Equal(ResultStatus.Forbidden,
            (await lockedTarget.Service.ResolveAsync(lockedSession.Value.Id, default)).Status);
        Assert.Single(lockedTarget.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);

        var removedMembership = CreateFixture();
        var removedSession = await removedMembership.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        removedMembership.Tenants.RemoveMembership(TenantId, TargetId);
        Assert.Equal(ResultStatus.Forbidden,
            (await removedMembership.Service.ResolveAsync(removedSession.Value.Id, default)).Status);
        Assert.Single(removedMembership.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);

        var inactiveTenant = CreateFixture();
        var inactiveSession = await inactiveTenant.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        inactiveTenant.Tenants.DeactivateTenant();
        Assert.Equal(ResultStatus.Forbidden,
            (await inactiveTenant.Service.ResolveAsync(inactiveSession.Value.Id, default)).Status);
        Assert.Single(inactiveTenant.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);

        var disabledActor = CreateFixture();
        var actorSession = await disabledActor.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        disabledActor.Accounts[ActorId] = Account(ActorId, AuthAccountStatus.Disabled, PlatformRole.Support);
        Assert.Equal(ResultStatus.Forbidden,
            (await disabledActor.Service.ResolveAsync(actorSession.Value.Id, default)).Status);
        Assert.Single(disabledActor.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);

        var demotedActor = CreateFixture();
        var demotedSession = await demotedActor.Service.StartAsync(TenantId, TargetId, Reason, null, default);
        demotedActor.Accounts[ActorId] = Account(ActorId, AuthAccountStatus.Active, PlatformRole.User);
        Assert.Equal(ResultStatus.Forbidden,
            (await demotedActor.Service.ResolveAsync(demotedSession.Value.Id, default)).Status);
        Assert.Single(demotedActor.Audit.Events, item => item.Action == AuditActions.AssistedAccessDenied);
    }

    private static Fixture CreateFixture(
        AuthAccountStatus targetStatus = AuthAccountStatus.Active,
        PlatformRole actorRole = PlatformRole.Support,
        PlatformRole? storedActorRole = null)
    {
        var now = new DateTimeOffset(2026, 7, 29, 20, 0, 0, TimeSpan.Zero);
        var accessor = new FakeAccessAccessor(new PlatformAccessContext(ActorId, actorRole));
        var accountItems = new Dictionary<string, AuthAccountAccess>
        {
            [ActorId] = Account(ActorId, AuthAccountStatus.Active, storedActorRole ?? actorRole),
            [TargetId] = Account(TargetId, targetStatus, PlatformRole.User),
            ["other-user"] = Account("other-user", AuthAccountStatus.Active, PlatformRole.User)
        };
        var accounts = new FakeAccountReader(accountItems);
        var tenants = new FakeTenantRepository(
            new Tenant(TenantId, "Tenant", "tenant", TenantStatus.Active, now.UtcDateTime, now.UtcDateTime),
            [
                new Membership(Guid.NewGuid(), TenantId, TargetId, MembershipRole.Member,
                    MembershipStatus.Active, now.UtcDateTime, now.UtcDateTime, 1),
                new Membership(Guid.NewGuid(), TenantId, "other-user", MembershipRole.Member,
                    MembershipStatus.Active, now.UtcDateTime, now.UtcDateTime, 1)
            ]);
        var audit = new FakeAuditStore();
        var clock = new ManualTimeProvider(now);
        var service = new AssistedAccessService(
            accessor, accessor, new PlatformAuthorizationService(), accounts, tenants, tenants, audit,
            Options.Create(new AuthenticationOptions
            {
                AssistedAccessDefaultMinutes = 10,
                AssistedAccessMaximumMinutes = 15
            }),
            clock,
            new HttpContextAccessor { HttpContext = new DefaultHttpContext { TraceIdentifier = "test-correlation" } });
        return new Fixture(service, accessor, audit, tenants, clock, accountItems);
    }

    private static AuthAccountAccess Account(
        string id,
        AuthAccountStatus status,
        PlatformRole role,
        DateTimeOffset? lockedUntilUtc = null) =>
        new(new AuthUser(id, $"{id}@example.test", id, status, lockedUntilUtc), role);

    private sealed record Fixture(
        AssistedAccessService Service,
        FakeAccessAccessor Accessor,
        FakeAuditStore Audit,
        FakeTenantRepository Tenants,
        ManualTimeProvider Clock,
        Dictionary<string, AuthAccountAccess> Accounts);

    private sealed class FakeAccessAccessor(PlatformAccessContext current)
        : IPlatformAccessAccessor, IAssistedAccessContextActivator
    {
        public PlatformAccessContext? Current { get; set; } = current;
        public bool TryActivate(PlatformAccessContext context)
        {
            if (Current?.ActorUserId != context.ActorUserId) return false;
            Current = context;
            return true;
        }
    }

    private sealed class FakeAccountReader(IReadOnlyDictionary<string, AuthAccountAccess> accounts)
        : IAuthAccountReader
    {
        public Task<AuthAccountAccess?> GetByIdAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult(accounts.GetValueOrDefault(userId));

        public Task<IReadOnlyList<AuthAccountAccess>> ListByIdsAsync(
            IReadOnlyCollection<string> userIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AuthAccountAccess>>(userIds
                .Select(userId => accounts.GetValueOrDefault(userId))
                .Where(account => account is not null)
                .Cast<AuthAccountAccess>()
                .ToList());
    }

    private sealed class FakeTenantRepository(Tenant tenant, IReadOnlyList<Membership> memberships)
        : ITenantRepository, IMembershipRepository
    {
        private Tenant currentTenant = tenant;
        private readonly List<Membership> currentMemberships = memberships.ToList();

        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult(currentTenant.Id == tenantId ? currentTenant : null);
        public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
            Task.FromResult(currentTenant.Slug == slug ? currentTenant : null);
        public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Tenant>>([currentTenant]);
        public Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken) =>
            Task.FromResult(currentMemberships.SingleOrDefault(item => item.TenantId == tenantId && item.UserId == userId));
        public Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Membership>>(currentMemberships.Where(item => item.UserId == userId).ToList());
        public Task<IReadOnlyList<string>> ListUserIdsAsync(Guid tenantId, MembershipStatus status, int limit,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MembershipPage> ListAsync(Guid tenantId, MembershipStatus status,
            IReadOnlyCollection<string>? accountUserIds, int page, int pageSize,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<Membership>> AddAsync(AddMembershipMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<Membership>> ChangeRoleAsync(ChangeMembershipRoleMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<Membership>> DeactivateAsync(DeactivateMembershipMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task WriteDeniedAuditAsync(MembershipOperation operation, Guid tenantId, MembershipActor actor,
            string reasonCode, Guid? membershipId, string? targetUserId, MembershipRole? oldRole,
            MembershipRole? newRole, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void RemoveMembership(Guid tenantId, string userId) =>
            currentMemberships.RemoveAll(item => item.TenantId == tenantId && item.UserId == userId);

        public void DeactivateTenant()
        {
            currentTenant = currentTenant with { Status = TenantStatus.Inactive };
        }
    }

    private sealed class FixedTenantContextAccessor(Guid tenantId) : ITenantContextAccessor
    {
        public Result<Guid> GetRequiredTenantId() => Result<Guid>.Success(tenantId);
    }

    private sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; private set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan duration) => Now = Now.Add(duration);
    }

    private sealed class FakeAuditStore : IAssistedAccessAuditStore
    {
        private readonly SemaphoreSlim startLock = new(1, 1);
        private readonly SemaphoreSlim sessionLock = new(1, 1);
        private readonly object sync = new();
        public List<AuditEvent> Events { get; } = [];

        public async Task<T> SerializeStartAsync<T>(string actorUserId, Func<CancellationToken, Task<T>> action,
            CancellationToken cancellationToken)
        {
            await startLock.WaitAsync(cancellationToken);
            try { return await action(cancellationToken); }
            finally { startLock.Release(); }
        }

        public async Task<T> SerializeSessionAsync<T>(Guid sessionId, Func<CancellationToken, Task<T>> action,
            CancellationToken cancellationToken)
        {
            await sessionLock.WaitAsync(cancellationToken);
            try { return await action(cancellationToken); }
            finally { sessionLock.Release(); }
        }

        public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
        {
            auditEvent.Validate();
            lock (sync) Events.Add(auditEvent);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditEvent>> GetAsync(Guid sessionId, CancellationToken cancellationToken)
        {
            lock (sync)
                return Task.FromResult<IReadOnlyList<AuditEvent>>(
                    Events.Where(item => item.AssistedAccessSessionId == sessionId).ToList());
        }

        public Task<Guid?> GetActiveSessionIdAsync(string actorUserId, CancellationToken cancellationToken)
        {
            lock (sync)
            {
                var active = Events.Where(item => item.ActorUserId == actorUserId && item.AssistedAccessSessionId.HasValue)
                    .GroupBy(item => item.AssistedAccessSessionId!.Value)
                    .SingleOrDefault(group => group.Any(item => item.Action == AuditActions.AssistedAccessStarted) &&
                        !group.Any(item => AuditActions.IsAssistedTerminal(item.Action)));
                return Task.FromResult<Guid?>(active?.Key);
            }
        }

        public Task<bool> TryWriteTerminalAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
        {
            auditEvent.Validate();
            lock (sync)
            {
                if (Events.Any(item => item.AssistedAccessSessionId == auditEvent.AssistedAccessSessionId &&
                    AuditActions.IsAssistedTerminal(item.Action))) return Task.FromResult(false);
                Events.Add(auditEvent);
                return Task.FromResult(true);
            }
        }
    }
}
