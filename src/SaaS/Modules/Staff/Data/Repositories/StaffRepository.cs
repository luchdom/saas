using System.Data;
using System.Linq.Expressions;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Staff.Data.Entities;
using SaaS.Modules.Staff.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Staff.Data.Repositories;

internal sealed class StaffRepository(StaffDbContext dbContext, PeopleDirectoryAccess access,
    IAuditEventWriter auditWriter, TimeProvider timeProvider) : IStaffRepository, IStaffPickerReader
{
    private const long CreateLockSeed = 0x53544146;

    public Task<StaffPage<StaffProfile>> ListAsync(Guid tenantId, string? search, int page, int pageSize,
        CancellationToken cancellationToken) =>
        ListAsync(tenantId, search, page, pageSize, StaffDataMapper.Profile, cancellationToken);

    public Task<StaffPage<StaffPickerEntry>> ListPickerAsync(Guid tenantId, string? search, int page, int pageSize,
        CancellationToken cancellationToken) =>
        ListAsync(tenantId, search, page, pageSize, StaffDataMapper.PickerEntry, cancellationToken);

    public Task<StaffProfile?> GetAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
        Active(tenantId).AsNoTracking().Where(staff => staff.Id == id).Select(StaffDataMapper.Profile)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<StaffPickerEntry?> GetPickerAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
        Active(tenantId).AsNoTracking().Where(staff => staff.Id == id).Select(StaffDataMapper.PickerEntry)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, StaffPickerEntry>> GetPickersAsync(
        Guid tenantId, Guid[] ids, CancellationToken cancellationToken) =>
        await Active(tenantId).AsNoTracking().Where(staff => ids.Contains(staff.Id)).Select(StaffDataMapper.PickerEntry)
            .ToDictionaryAsync(staff => staff.Id, cancellationToken);

    public Task<StaffPickerEntry?> GetFirstPickerAsync(Guid tenantId, CancellationToken cancellationToken) =>
        Active(tenantId).AsNoTracking().OrderBy(staff => staff.FullName).ThenBy(staff => staff.Id)
            .Select(StaffDataMapper.PickerEntry).FirstOrDefaultAsync(cancellationToken);

    public Task<Result<StaffProfile>> CreateAsync(PersonDirectoryActor actor, Guid requestId, StaffDetails details,
        CancellationToken cancellationToken) =>
        WriteAsync(actor, AuditActions.StaffCreated, async token =>
        {
            // Retain the creation ID on archived rows and serialize same-tenant retries.
            var lockKey = $"{actor.TenantId:N}/{requestId:N}";
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, {CreateLockSeed}))", token);
            var existing = await dbContext.StaffProfiles.AsNoTracking().SingleOrDefaultAsync(
                staff => staff.TenantId == actor.TenantId && staff.Id == requestId, token);
            if (existing is not null)
            {
                return existing is { IsActive: true, Version: 1 } && StaffDataMapper.ToDetails(existing) == details
                    ? Result<StaffProfile>.Success(StaffDataMapper.ToModel(existing))
                    : CreationConflict();
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var created = new StaffEntity
            {
                TenantId = actor.TenantId,
                Id = requestId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            StaffDataMapper.Apply(created, details);
            dbContext.StaffProfiles.Add(created);
            return Result<StaffProfile>.Created(StaffDataMapper.ToModel(created));
        }, cancellationToken);

    public Task<Result<StaffProfile>> UpdateAsync(PersonDirectoryActor actor, Guid id, long expectedVersion,
        StaffDetails details, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, expectedVersion, AuditActions.StaffUpdated, staff => StaffDataMapper.Apply(staff, details),
            cancellationToken);

    public Task<Result<StaffProfile>> ArchiveAsync(PersonDirectoryActor actor, Guid id, long expectedVersion,
        CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, expectedVersion, AuditActions.StaffArchived, staff => staff.IsActive = false,
            cancellationToken);

    private IQueryable<StaffEntity> Active(Guid tenantId) =>
        dbContext.StaffProfiles.Where(staff => staff.TenantId == tenantId && staff.IsActive);

    private async Task<StaffPage<T>> ListAsync<T>(Guid tenantId, string? search, int page, int pageSize,
        Expression<Func<StaffEntity, T>> projection, CancellationToken cancellationToken)
    {
        var query = Active(tenantId).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var literal = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var pattern = $"%{literal}%";
            query = query.Where(staff => EF.Functions.ILike(staff.FullName, pattern, "\\") ||
                (staff.Title != null && EF.Functions.ILike(staff.Title, pattern, "\\")));
        }

        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(staff => staff.FullName).ThenBy(staff => staff.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(projection).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    private Task<Result<StaffProfile>> ChangeAsync(PersonDirectoryActor actor, Guid id, long expectedVersion,
        string action, Action<StaffEntity> change, CancellationToken cancellationToken) =>
        WriteAsync(actor, action, async token =>
        {
            var staff = await Active(actor.TenantId).SingleOrDefaultAsync(entry => entry.Id == id, token);
            if (staff is null)
                return Result<StaffProfile>.NotFound();
            if (staff.Version != expectedVersion)
                return Stale();

            change(staff);
            staff.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            staff.Version++;
            return Result<StaffProfile>.Success(StaffDataMapper.ToModel(staff));
        }, cancellationToken);

    private async Task<Result<StaffProfile>> WriteAsync(PersonDirectoryActor actor, string action,
        Func<CancellationToken, Task<Result<StaffProfile>>> write, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, cancellationToken);
            var shared = new SharedRelationalTransaction(
                dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
            if (!await access.CanWriteAsync(actor, managerOnly: true, shared, cancellationToken))
                return Result<StaffProfile>.Forbidden();

            var result = await write(cancellationToken);
            if (!result.IsSuccess || !dbContext.ChangeTracker.HasChanges())
                return result;

            await dbContext.SaveChangesAsync(cancellationToken);
            await auditWriter.WriteAsync(new AuditEvent(Guid.NewGuid(), actor.UserId, null, actor.TenantId,
                action, AuditOutcome.Succeeded, actor.CorrelationId, timeProvider.GetUtcNow()), shared, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return Stale();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_staff_profiles" })
        {
            dbContext.ChangeTracker.Clear();
            return CreationConflict();
        }
    }

    private static Result<StaffProfile> Stale() =>
        Result<StaffProfile>.Conflict("This staff profile changed. Reload Staff before trying again.");

    private static Result<StaffProfile> CreationConflict() =>
        Result<StaffProfile>.Conflict("This creation request was already used. Reload Staff before trying again.");
}
