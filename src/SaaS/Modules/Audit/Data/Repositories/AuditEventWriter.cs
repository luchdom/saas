using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Audit.Data.Entities;
using SaaS.Modules.Audit.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Audit.Data.Repositories;

public sealed class AuditEventWriter(AuditDbContext dbContext)
    : IAuditEventWriter, IAssistedAccessAuditStore, IAssistedAccessAuditHistoryStore
{
    private const long AssistedStartLockSeed = 0x53414153;
    private const long AssistedSessionLockSeed = 0x53455353;

    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        try
        {
            dbContext.AuditEvents.Add(AuditEventDataMapper.ToEntity(auditEvent));
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or TimeoutException)
        {
            dbContext.ChangeTracker.Clear();
            throw new AuditWriteException("The audit event could not be persisted.", exception);
        }
    }

    public async Task WriteAsync(
        AuditEvent auditEvent,
        SharedRelationalTransaction transaction,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.EnlistAsync(transaction, cancellationToken);
            dbContext.AuditEvents.Add(AuditEventDataMapper.ToEntity(auditEvent));
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or TimeoutException)
        {
            dbContext.ChangeTracker.Clear();
            throw new AuditWriteException("The audit event could not be persisted.", exception);
        }
    }

    public async Task<T> SerializeStartAsync<T>(
        string actorUserId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        return await SerializeAsync(actorUserId, AssistedStartLockSeed, action, cancellationToken);
    }

    public async Task<T> SerializeSessionAsync<T>(
        Guid sessionId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        return await SerializeAsync(sessionId.ToString("N"), AssistedSessionLockSeed, action, cancellationToken);
    }

    private async Task<T> SerializeAsync<T>(
        string lockKey,
        long seed,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational())
        {
            return await action(cancellationToken);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, {seed}))",
                cancellationToken);
            var result = await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<IReadOnlyList<AuditEvent>> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var entities = await dbContext.AuditEvents
            .AsNoTracking()
            .Where(item => item.AssistedAccessSessionId == sessionId)
            .OrderBy(item => item.OccurredAtUtc)
            .ThenBy(item => item.Action)
            .ToListAsync(cancellationToken);
        return entities.Select(AuditEventDataMapper.ToModel).ToList();
    }

    public async Task<Guid?> GetActiveSessionIdAsync(
        string actorUserId,
        CancellationToken cancellationToken)
    {
        var events = await dbContext.AuditEvents
            .AsNoTracking()
            .Where(item => item.ActorUserId == actorUserId && item.AssistedAccessSessionId != null)
            .Select(item => new { item.AssistedAccessSessionId, item.Action })
            .ToListAsync(cancellationToken);

        var activeIds = events
            .GroupBy(item => item.AssistedAccessSessionId!.Value)
            .Where(group => group.Any(item => item.Action == AuditActions.AssistedAccessStarted) &&
                !group.Any(item => AuditActions.IsAssistedTerminal(item.Action)))
            .Select(group => group.Key)
            .Take(2)
            .ToList();

        return activeIds.Count switch
        {
            0 => null,
            1 => activeIds[0],
            _ => throw new InvalidOperationException("Multiple active assisted-access sessions violate the lifecycle invariant.")
        };
    }

    public async Task<bool> TryWriteTerminalAsync(
        AuditEvent auditEvent,
        CancellationToken cancellationToken)
    {
        if (!AuditActions.IsAssistedTerminal(auditEvent.Action))
        {
            throw new ArgumentException("Only assisted-access terminal events use the concurrency-safe writer.", nameof(auditEvent));
        }

        auditEvent.Validate();
        if (dbContext.Database.IsRelational())
        {
            var inserted = await dbContext.Database.ExecuteSqlInterpolatedAsync($$"""
                INSERT INTO audit_events
                    ("Id", "ActorUserId", "TargetUserId", "TenantId", "Action", "Outcome",
                     "CorrelationId", "OccurredAtUtc", "AssistedAccessSessionId", "Reason", "ExpiresAtUtc")
                VALUES
                    ({{auditEvent.Id}}, {{auditEvent.ActorUserId}}, {{auditEvent.TargetUserId}}, {{auditEvent.TenantId}},
                     {{auditEvent.Action}}, {{auditEvent.Outcome.ToString()}}, {{auditEvent.CorrelationId}},
                     {{auditEvent.OccurredAtUtc}}, {{auditEvent.AssistedAccessSessionId}}, {{auditEvent.Reason}},
                     {{auditEvent.ExpiresAtUtc}})
                ON CONFLICT DO NOTHING
                """, cancellationToken);
            return inserted == 1;
        }

        dbContext.AuditEvents.Add(AuditEventDataMapper.ToEntity(auditEvent));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or TimeoutException)
        {
            dbContext.ChangeTracker.Clear();
            throw new AuditWriteException("The assisted-access terminal event could not be persisted.", exception);
        }
    }

    public async Task<IReadOnlyList<AssistedAccessAuditFilterSeed>> GetHistoryFilterSeedsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        DateTimeOffset snapshotUtc,
        string? actorUserId,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var rows = await HistoryRoots(fromUtc, toUtc, snapshotUtc, actorUserId, tenantId)
            .OrderByDescending(item => item.OccurredAtUtc).ThenByDescending(item => item.Id)
            .Take(5_000)
            .Select(item => new { item.Id, item.ActorUserId, item.TargetUserId, item.TenantId })
            .ToListAsync(cancellationToken);
        return rows.Select(item => new AssistedAccessAuditFilterSeed(
            item.Id, item.ActorUserId!, item.TargetUserId!, item.TenantId!.Value)).ToList();
    }

    public async Task<AssistedAccessAuditPage> GetHistoryPageAsync(
        AssistedAccessAuditQuery query,
        CancellationToken cancellationToken)
    {
        var roots = HistoryRoots(query.FromUtc, query.ToUtc, query.SnapshotUtc,
            query.ActorUserId, query.TenantId);
        if (query.TargetUserId is not null)
            roots = roots.Where(item => item.TargetUserId == query.TargetUserId);
        roots = ApplyOutcome(roots, query.Outcome);
        var total = await roots.CountAsync(cancellationToken);
        var requested = await roots.OrderByDescending(item => item.OccurredAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var sessionIds = requested.Select(item => item.AssistedAccessSessionId!.Value).ToList();
        var lifecycle = await dbContext.AuditEvents.AsNoTracking()
            .Where(item => item.AssistedAccessSessionId != null && sessionIds.Contains(item.AssistedAccessSessionId.Value))
            .OrderBy(item => item.OccurredAtUtc).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        var bySession = lifecycle.GroupBy(item => item.AssistedAccessSessionId!.Value)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<AuditEvent>)group
                .Select(AuditEventDataMapper.ToModel).ToList());
        return new AssistedAccessAuditPage(requested.Select(root => new AssistedAccessAuditSession(
            AuditEventDataMapper.ToModel(root), bySession.GetValueOrDefault(root.AssistedAccessSessionId!.Value) ?? [])).ToList(), total);
    }

    public async Task<AssistedAccessAuditSession?> GetHistoryRecordAsync(
        Guid recordId,
        string? actorUserId,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var roots = dbContext.AuditEvents.AsNoTracking().Where(item =>
            item.Id == recordId && item.Action == AuditActions.AssistedAccessRequested &&
            item.AssistedAccessSessionId != null && item.ActorUserId != null &&
            item.TargetUserId != null && item.TenantId != null);
        if (actorUserId is not null) roots = roots.Where(item => item.ActorUserId == actorUserId);
        if (tenantId.HasValue) roots = roots.Where(item => item.TenantId == tenantId);
        var root = await roots.SingleOrDefaultAsync(cancellationToken);
        if (root is null) return null;
        var lifecycle = await GetAsync(root.AssistedAccessSessionId!.Value, cancellationToken);
        return new AssistedAccessAuditSession(AuditEventDataMapper.ToModel(root), lifecycle);
    }

    private IQueryable<AuditEventEntity> HistoryRoots(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, DateTimeOffset snapshotUtc,
        string? actorUserId, Guid? tenantId)
    {
        var roots = dbContext.AuditEvents.AsNoTracking().Where(item =>
            item.Action == AuditActions.AssistedAccessRequested &&
            item.AssistedAccessSessionId != null && item.ActorUserId != null &&
            item.TargetUserId != null && item.TenantId != null &&
            item.OccurredAtUtc >= fromUtc && item.OccurredAtUtc < toUtc &&
            item.OccurredAtUtc < snapshotUtc);
        if (actorUserId is not null) roots = roots.Where(item => item.ActorUserId == actorUserId);
        if (tenantId.HasValue) roots = roots.Where(item => item.TenantId == tenantId);
        return roots;
    }

    private IQueryable<AuditEventEntity> ApplyOutcome(
        IQueryable<AuditEventEntity> roots, AssistedAccessAuditOutcome? outcome) => outcome switch
    {
        AssistedAccessAuditOutcome.Started => roots.Where(root =>
            dbContext.AuditEvents.Any(item => item.AssistedAccessSessionId == root.AssistedAccessSessionId && item.Action == AuditActions.AssistedAccessStarted) &&
            !dbContext.AuditEvents.Any(item => item.AssistedAccessSessionId == root.AssistedAccessSessionId &&
                (item.Action == AuditActions.AssistedAccessDenied || item.Action == AuditActions.AssistedAccessExpired || item.Action == AuditActions.AssistedAccessEnded))),
        AssistedAccessAuditOutcome.Ended => roots.Where(root => dbContext.AuditEvents.Any(item =>
            item.AssistedAccessSessionId == root.AssistedAccessSessionId && item.Action == AuditActions.AssistedAccessEnded)),
        AssistedAccessAuditOutcome.Expired => roots.Where(root => dbContext.AuditEvents.Any(item =>
            item.AssistedAccessSessionId == root.AssistedAccessSessionId && item.Action == AuditActions.AssistedAccessExpired)),
        AssistedAccessAuditOutcome.Denied => roots.Where(root => dbContext.AuditEvents.Any(item =>
            item.AssistedAccessSessionId == root.AssistedAccessSessionId && item.Action == AuditActions.AssistedAccessDenied)),
        _ => roots
    };
}
