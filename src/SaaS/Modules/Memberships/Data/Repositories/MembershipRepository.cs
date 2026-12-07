using System.Data;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Memberships.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Memberships.Data.Repositories;

public sealed class MembershipRepository(
    MembershipsDbContext dbContext,
    IMembershipAccountReader accountReader,
    IMembershipTenantReader tenantReader,
    IPlatformAuthorizationService platformAuthorizationService,
    IAuditEventWriter auditWriter,
    TimeProvider timeProvider) : IMembershipRepository, IMembershipAuthorityReader
{
    private const long TenantMutationLockSeed = 0x4D454D42;

    public async Task<Membership?> GetForShareAsync(
        Guid tenantId, string userId, SharedRelationalTransaction transaction, CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        var entity = await dbContext.Memberships.FromSqlInterpolated(
                $"SELECT * FROM tenant_memberships WHERE \"TenantId\" = {tenantId} AND \"UserId\" = {userId} FOR SHARE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        return entity is null ? null : MembershipDataMapper.ToModel(entity);
    }

    public async Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Memberships.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.UserId == userId, cancellationToken);
        return entity is null ? null : MembershipDataMapper.ToModel(entity);
    }

    public async Task<IReadOnlyList<Membership>> ListForUserAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var entities = await dbContext.Memberships.AsNoTracking()
            .Where(item => item.UserId == userId && item.Status == MembershipStatus.Active.ToString())
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return entities.Select(MembershipDataMapper.ToModel).OfType<Membership>().ToList();
    }

    public async Task<IReadOnlyList<string>> ListUserIdsAsync(
        Guid tenantId,
        MembershipStatus status,
        int limit,
        CancellationToken cancellationToken) =>
        await dbContext.Memberships.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.Status == status.ToString())
            .OrderBy(item => item.UserId)
            .Select(item => item.UserId)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task<MembershipPage> ListAsync(
        Guid tenantId,
        MembershipStatus status,
        IReadOnlyCollection<string>? accountUserIds,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Memberships.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.Status == status.ToString());
        if (accountUserIds is not null)
        {
            var ids = accountUserIds.Distinct(StringComparer.Ordinal).ToArray();
            query = query.Where(item => ids.Contains(item.UserId));
        }

        var total = await query.CountAsync(cancellationToken);
        var entities = await query
            .OrderBy(item => item.Role)
            .ThenBy(item => item.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new MembershipPage(
            entities.Select(MembershipDataMapper.ToModel).OfType<Membership>().ToList(),
            page,
            pageSize,
            total);
    }

    public Task<Result<Membership>> AddAsync(
        AddMembershipMutation mutation,
        CancellationToken cancellationToken) =>
        ExecuteMutationAsync(
            MembershipOperation.Add,
            mutation.TenantId,
            mutation.Actor,
            async (state, token) =>
            {
                if (!CanMutate(state, MembershipOperation.Add, null, mutation.Role))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        null, null, null, mutation.Role, Result<Membership>.Forbidden(), token);
                }

                var target = await accountReader.GetByEmailAsync(
                    mutation.Email, state.SharedTransaction, lockForShare: true, token);
                if (!IsEligibleTarget(target))
                {
                    return await DenyAsync(state, MembershipErrors.NotFound, "target_account_unavailable",
                        null, null, null, mutation.Role, Result<Membership>.NotFound(MembershipErrors.NotFound), token);
                }

                var existing = await dbContext.Memberships.FromSqlInterpolated(
                        $"SELECT * FROM tenant_memberships WHERE \"TenantId\" = {mutation.TenantId} AND \"UserId\" = {target!.UserId} FOR UPDATE")
                    .SingleOrDefaultAsync(token);
                MembershipRole? previousRole = existing is null ? null : ParseRole(existing.Role);
                if (!CanMutate(state, MembershipOperation.Add, existing, mutation.Role))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        existing?.Id, target!.UserId, previousRole, mutation.Role,
                        Result<Membership>.Forbidden(), token);
                }

                if (existing?.Status == MembershipStatus.Active.ToString())
                {
                    return await DenyAsync(state, MembershipErrors.AlreadyActive, "membership_already_active",
                        existing.Id, target!.UserId, previousRole, mutation.Role,
                        Result<Membership>.Conflict(MembershipErrors.AlreadyActive), token);
                }

                var now = timeProvider.GetUtcNow().UtcDateTime;
                var entity = existing ?? new MembershipEntity
                {
                    Id = Guid.NewGuid(),
                    TenantId = mutation.TenantId,
                    UserId = target!.UserId,
                    CreatedAtUtc = now,
                    Version = 0
                };
                entity.Role = mutation.Role.ToString();
                entity.Status = MembershipStatus.Active.ToString();
                entity.UpdatedAtUtc = now;
                entity.Version++;
                if (existing is null)
                {
                    dbContext.Memberships.Add(entity);
                }

                await dbContext.SaveChangesAsync(token);
                var model = RequireModel(entity);
                await WriteAuditAsync(state, AuditOutcome.Succeeded, entity.Id, entity.UserId,
                    previousRole, model.Role, mutation.Reason, token);
                return Result<Membership>.Success(model);
            },
            cancellationToken);

    public Task<Result<Membership>> ChangeRoleAsync(
        ChangeMembershipRoleMutation mutation,
        CancellationToken cancellationToken) =>
        ExecuteMutationAsync(
            MembershipOperation.ChangeRole,
            mutation.TenantId,
            mutation.Actor,
            async (state, token) =>
            {
                if (!CanInspectTarget(state, MembershipOperation.ChangeRole))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        null, null, null, mutation.Role, Result<Membership>.Forbidden(), token);
                }

                var entity = await dbContext.Memberships.FromSqlInterpolated(
                        $"SELECT * FROM tenant_memberships WHERE \"Id\" = {mutation.MembershipId} AND \"TenantId\" = {mutation.TenantId} FOR UPDATE")
                    .SingleOrDefaultAsync(token);
                if (entity is null || entity.Status != MembershipStatus.Active.ToString())
                {
                    return await DenyAsync(state, MembershipErrors.NotFound, "membership_unavailable",
                        null, null, null, mutation.Role, Result<Membership>.NotFound(MembershipErrors.NotFound), token);
                }

                var oldRole = ParseRole(entity.Role);
                var target = await accountReader.GetByIdAsync(
                    entity.UserId, state.SharedTransaction, lockForShare: true, token);
                if (!IsEligibleTarget(target))
                {
                    return await DenyAsync(state, MembershipErrors.NotFound, "target_account_unavailable",
                        entity.Id, entity.UserId, oldRole, mutation.Role,
                        Result<Membership>.NotFound(MembershipErrors.NotFound), token);
                }
                if (!CanMutate(state, MembershipOperation.ChangeRole, entity, mutation.Role))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        entity.Id, entity.UserId, oldRole, mutation.Role, Result<Membership>.Forbidden(), token);
                }
                if (entity.Version != mutation.ExpectedVersion)
                {
                    return await DenyAsync(state, MembershipErrors.StaleVersion, "stale_membership_version",
                        entity.Id, entity.UserId, oldRole, mutation.Role,
                        Result<Membership>.Conflict(MembershipErrors.StaleVersion), token);
                }
                if (oldRole == mutation.Role)
                {
                    return await DenyAsync(state, MembershipErrors.NoRoleChange, "membership_role_unchanged",
                        entity.Id, entity.UserId, oldRole, mutation.Role,
                        Result<Membership>.Conflict(MembershipErrors.NoRoleChange), token);
                }
                if (oldRole is MembershipRole.Owner && mutation.Role is not MembershipRole.Owner &&
                    await ActiveOwnerCountAsync(mutation.TenantId, token) <= 1)
                {
                    return await DenyAsync(state, MembershipErrors.FinalOwner, "final_active_owner",
                        entity.Id, entity.UserId, oldRole, mutation.Role,
                        Result<Membership>.Conflict(MembershipErrors.FinalOwner), token);
                }

                entity.Role = mutation.Role.ToString();
                entity.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
                entity.Version++;
                await dbContext.SaveChangesAsync(token);
                var model = RequireModel(entity);
                await WriteAuditAsync(state, AuditOutcome.Succeeded, entity.Id, entity.UserId,
                    oldRole, mutation.Role, mutation.Reason, token);
                return Result<Membership>.Success(model);
            },
            cancellationToken);

    public Task<Result<Membership>> DeactivateAsync(
        DeactivateMembershipMutation mutation,
        CancellationToken cancellationToken) =>
        ExecuteMutationAsync(
            MembershipOperation.Deactivate,
            mutation.TenantId,
            mutation.Actor,
            async (state, token) =>
            {
                if (!CanInspectTarget(state, MembershipOperation.Deactivate))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        null, null, null, null, Result<Membership>.Forbidden(), token);
                }

                var entity = await dbContext.Memberships.FromSqlInterpolated(
                        $"SELECT * FROM tenant_memberships WHERE \"Id\" = {mutation.MembershipId} AND \"TenantId\" = {mutation.TenantId} FOR UPDATE")
                    .SingleOrDefaultAsync(token);
                if (entity is null)
                {
                    return await DenyAsync(state, MembershipErrors.NotFound, "membership_unavailable",
                        null, null, null, null, Result<Membership>.NotFound(MembershipErrors.NotFound), token);
                }

                var oldRole = ParseRole(entity.Role);
                _ = await accountReader.GetByIdAsync(
                    entity.UserId, state.SharedTransaction, lockForShare: true, token);
                if (!CanMutate(state, MembershipOperation.Deactivate, entity, null))
                {
                    return await DenyAsync(state, "forbidden", "actor_not_authorized",
                        entity.Id, entity.UserId, oldRole, null, Result<Membership>.Forbidden(), token);
                }
                if (entity.Version != mutation.ExpectedVersion)
                {
                    return await DenyAsync(state, MembershipErrors.StaleVersion, "stale_membership_version",
                        entity.Id, entity.UserId, oldRole, null,
                        Result<Membership>.Conflict(MembershipErrors.StaleVersion), token);
                }
                if (entity.Status == MembershipStatus.Inactive.ToString())
                {
                    return await DenyAsync(state, MembershipErrors.AlreadyInactive, "membership_already_inactive",
                        entity.Id, entity.UserId, oldRole, null,
                        Result<Membership>.Conflict(MembershipErrors.AlreadyInactive), token);
                }
                if (oldRole is MembershipRole.Owner && await ActiveOwnerCountAsync(mutation.TenantId, token) <= 1)
                {
                    return await DenyAsync(state, MembershipErrors.FinalOwner, "final_active_owner",
                        entity.Id, entity.UserId, oldRole, null,
                        Result<Membership>.Conflict(MembershipErrors.FinalOwner), token);
                }

                entity.Status = MembershipStatus.Inactive.ToString();
                entity.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
                entity.Version++;
                await dbContext.SaveChangesAsync(token);
                var model = RequireModel(entity);
                await WriteAuditAsync(state, AuditOutcome.Succeeded, entity.Id, entity.UserId,
                    oldRole, null, mutation.Reason, token);
                return Result<Membership>.Success(model);
            },
            cancellationToken);

    public async Task WriteDeniedAuditAsync(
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
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var shared = new SharedRelationalTransaction(
            dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
        await WriteAuditAsync(
            new MutationState(operation, tenantId, actor, shared, null, null),
            AuditOutcome.Denied,
            membershipId,
            targetUserId,
            oldRole,
            newRole,
            reasonCode,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Result<Membership>> ExecuteMutationAsync(
        MembershipOperation operation,
        Guid tenantId,
        MembershipActor actor,
        Func<MutationState, CancellationToken, Task<Result<Membership>>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var shared = new SharedRelationalTransaction(
                dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
            await accountReader.LockAuthorityAsync(shared, cancellationToken);
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({tenantId.ToString("N")}, {TenantMutationLockSeed}))",
                cancellationToken);

            var tenant = await tenantReader.GetAsync(tenantId, shared, lockForShare: true, cancellationToken);
            var actorAccount = await accountReader.GetByIdAsync(
                actor.UserId, shared, lockForShare: true, cancellationToken);
            var actorMembership = await dbContext.Memberships.FromSqlInterpolated(
                    $"SELECT * FROM tenant_memberships WHERE \"TenantId\" = {tenantId} AND \"UserId\" = {actor.UserId} AND \"Status\" = {MembershipStatus.Active.ToString()} FOR SHARE")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken);
            var state = new MutationState(operation, tenantId, actor, shared, actorAccount, actorMembership);

            if (actor.SelectedTenantId != tenantId || actor.IsAssisted || tenant is not { IsActive: true } ||
                actorAccount is null || !actorAccount.CanSignIn ||
                actorAccount.PlatformRole != actor.ClaimedPlatformRole)
            {
                var denied = await DenyAsync(state, "forbidden", "actor_or_tenant_unavailable",
                    null, null, null, null, Result<Membership>.Forbidden(), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return denied;
            }

            var result = await action(state, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception) when (HasPostgresSqlState(
            exception, PostgresErrorCodes.SerializationFailure))
        {
            dbContext.ChangeTracker.Clear();
            await WriteDeniedAuditAsync(operation, tenantId, actor, "concurrent_authority_change",
                null, null, null, null, cancellationToken);
            return Result<Membership>.Conflict(MembershipErrors.ConcurrentAuthorityChange);
        }
        catch (Exception exception) when (
            operation is MembershipOperation.Add &&
            HasPostgresSqlState(exception, PostgresErrorCodes.UniqueViolation))
        {
            dbContext.ChangeTracker.Clear();
            await WriteDeniedAuditAsync(operation, tenantId, actor, "membership_already_active",
                null, null, null, null, cancellationToken);
            return Result<Membership>.Conflict(MembershipErrors.AlreadyActive);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            await WriteDeniedAuditAsync(operation, tenantId, actor, "stale_membership_version",
                null, null, null, null, cancellationToken);
            return Result<Membership>.Conflict(MembershipErrors.StaleVersion);
        }
    }

    private bool CanMutate(
        MutationState state,
        MembershipOperation operation,
        MembershipEntity? targetMembership,
        MembershipRole? requestedRole)
    {
        MembershipRole? actorRole = state.ActorMembership is not null &&
            TryParseRole(state.ActorMembership.Role, out var parsedActorRole)
                ? parsedActorRole
                : null;
        MembershipRole? targetRole = targetMembership is not null &&
            TryParseRole(targetMembership.Role, out var parsedTargetRole)
                ? parsedTargetRole
                : null;
        return MembershipAuthorization.CanMutate(
            platformAuthorizationService,
            state.ActorAccount,
            actorRole,
            operation,
            targetRole,
            requestedRole);
    }

    private bool CanInspectTarget(MutationState state, MembershipOperation operation)
    {
        MembershipRole? actorRole = state.ActorMembership is not null &&
            TryParseRole(state.ActorMembership.Role, out var parsedActorRole)
                ? parsedActorRole
                : null;
        return MembershipAuthorization.CanInspectTarget(
            platformAuthorizationService,
            state.ActorAccount,
            actorRole,
            operation);
    }

    private async Task<Result<Membership>> DenyAsync(
        MutationState state,
        string _error,
        string reasonCode,
        Guid? membershipId,
        string? targetUserId,
        MembershipRole? oldRole,
        MembershipRole? newRole,
        Result<Membership> result,
        CancellationToken cancellationToken)
    {
        await WriteAuditAsync(state, AuditOutcome.Denied, membershipId, targetUserId,
            oldRole, newRole, reasonCode, cancellationToken);
        return result;
    }

    private Task WriteAuditAsync(
        MutationState state,
        AuditOutcome outcome,
        Guid? membershipId,
        string? targetUserId,
        MembershipRole? oldRole,
        MembershipRole? newRole,
        string? reason,
        CancellationToken cancellationToken) =>
        auditWriter.WriteAsync(
            new AuditEvent(
                Guid.NewGuid(),
                state.Actor.UserId,
                targetUserId,
                state.TenantId,
                ToAuditAction(state.Operation),
                outcome,
                state.Actor.CorrelationId,
                timeProvider.GetUtcNow(),
                Reason: reason,
                TargetMembershipId: membershipId,
                OldRole: oldRole?.ToString(),
                NewRole: newRole?.ToString()),
            state.SharedTransaction,
            cancellationToken);

    private async Task<int> ActiveOwnerCountAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await dbContext.Memberships.CountAsync(item =>
            item.TenantId == tenantId && item.Status == MembershipStatus.Active.ToString() &&
            item.Role == MembershipRole.Owner.ToString(), cancellationToken);

    private static bool IsEligibleTarget(MembershipAccount? target) =>
        target is { PlatformRole: PlatformRole.User, CanSignIn: true };

    private static Membership RequireModel(MembershipEntity entity) =>
        MembershipDataMapper.ToModel(entity)
        ?? throw new InvalidOperationException("The stored membership contains an invalid role or status.");

    private static MembershipRole ParseRole(string value) =>
        TryParseRole(value, out var role)
            ? role
            : throw new InvalidOperationException("The stored membership contains an invalid role.");

    private static bool TryParseRole(string value, out MembershipRole role) =>
        Enum.TryParse(value, true, out role) && Enum.IsDefined(role);

    private static bool HasPostgresSqlState(Exception exception, string sqlState)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException && postgresException.SqlState == sqlState)
            {
                return true;
            }
        }

        return false;
    }

    private static string ToAuditAction(MembershipOperation operation) => operation switch
    {
        MembershipOperation.Add => AuditActions.MembershipAdded,
        MembershipOperation.ChangeRole => AuditActions.MembershipRoleChanged,
        MembershipOperation.Deactivate => AuditActions.MembershipDeactivated,
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };

    private sealed record MutationState(
        MembershipOperation Operation,
        Guid TenantId,
        MembershipActor Actor,
        SharedRelationalTransaction SharedTransaction,
        MembershipAccount? ActorAccount,
        MembershipEntity? ActorMembership);
}
