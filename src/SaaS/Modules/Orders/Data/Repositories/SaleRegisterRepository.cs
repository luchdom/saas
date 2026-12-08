using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Orders.ApplySaleDraft;
using SaaS.Modules.Orders.Data.Entities;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Orders.Data.Repositories;

internal sealed class SaleRegisterRepository(
    OrdersDbContext dbContext,
    PeopleDirectoryAccess access,
    IAuditEventWriter audit,
    TimeProvider clock) : ISaleRegisterRepository
{
    private const long RegisterLockSeed = 0x53414C45;
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<SaleRegister> GetAsync(Guid tenantId, Guid registerId, CancellationToken cancellationToken) =>
        ToRegister(await dbContext.SaleRegisters.AsNoTracking().SingleOrDefaultAsync(
            register => register.TenantId == tenantId && register.RegisterId == registerId, cancellationToken));

    public async Task<Result<SaleRegisterView>> ApplyAsync(
        PersonDirectoryActor actor,
        Guid registerId,
        ApplySaleDraftCommand command,
        Func<SaleRegister, CancellationToken, Task<Result<SaleRegisterChange>>> edit,
        Func<SaleRegister, CancellationToken, Task<SaleRegisterView>> read,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            var shared = new SharedRelationalTransaction(dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
            if (!await access.CanWriteAsync(actor, managerOnly: false, shared, cancellationToken))
                return Result<SaleRegisterView>.Forbidden();

            // Lock even an uninitialized register so simultaneous first writes get the same version check.
            var lockKey = $"{actor.TenantId:N}/{registerId:N}";
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, {RegisterLockSeed}))", cancellationToken);

            var saved = await dbContext.SaleRegisters.SingleOrDefaultAsync(
                register => register.TenantId == actor.TenantId && register.RegisterId == registerId, cancellationToken);
            var current = ToRegister(saved);
            var fingerprint = Fingerprint(command);

            if (saved is not null)
            {
                var replay = await dbContext.SaleDraftCommands.AsNoTracking().SingleOrDefaultAsync(
                    candidate => candidate.TenantId == actor.TenantId && candidate.RegisterId == registerId &&
                        candidate.CommandId == command.CommandId, cancellationToken);
                if (replay is not null)
                {
                    if (replay.ActorUserId != actor.UserId || !replay.Fingerprint.SequenceEqual(fingerprint))
                        return Result<SaleRegisterView>.Conflict("This sale command ID was already used. Reload the register.");

                    var projection = await read(current, cancellationToken);
                    return Result<SaleRegisterView>.Success(projection with { AppliedVersion = replay.AppliedVersion });
                }
            }

            if (current.Version != command.ExpectedVersion)
                return Stale();

            var change = await edit(current, cancellationToken);
            if (!change.IsSuccess)
                return change.Map<SaleRegisterChange, SaleRegisterView>(_ => throw new InvalidOperationException("An unsuccessful edit cannot be committed."));

            saved ??= dbContext.SaleRegisters.Add(new SaleRegisterEntity { TenantId = actor.TenantId, RegisterId = registerId }).Entity;
            saved.Version = current.Version + 1;
            saved.Snapshot = JsonSerializer.Serialize(change.Value.State, SnapshotJson);
            dbContext.SaleDraftCommands.Add(new SaleDraftCommandEntity
            {
                TenantId = actor.TenantId,
                RegisterId = registerId,
                CommandId = command.CommandId,
                ActorUserId = actor.UserId,
                Fingerprint = fingerprint,
                AppliedVersion = saved.Version
            });

            await dbContext.SaveChangesAsync(cancellationToken);
            await audit.WriteAsync(new AuditEvent(Guid.NewGuid(), actor.UserId, null, actor.TenantId,
                AuditAction(command.Kind), AuditOutcome.Succeeded, actor.CorrelationId, clock.GetUtcNow()), shared, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<SaleRegisterView>.Success(new(
                new(saved.Version, change.Value.Projection), change.Value.PeopleDetached, saved.Version));
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return Stale();
        }
    }

    private static SaleRegister ToRegister(SaleRegisterEntity? entity)
    {
        if (entity is null)
            return SaleRegister.Empty;
        var state = JsonSerializer.Deserialize<SaleRegisterState>(entity.Snapshot, SnapshotJson)
            ?? throw new InvalidOperationException("The sale register snapshot is missing.");
        return new(entity.Version, state);
    }

    private static byte[] Fingerprint(ApplySaleDraftCommand command) =>
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            command.ExpectedVersion,
            command.Kind,
            command.CatalogItemId,
            command.LineId,
            command.CustomerId,
            command.StaffId,
            command.ParkedTicketId,
            command.Delta,
            command.TipMode,
            TipValue = command.TipValue?.ToString("G29", CultureInfo.InvariantCulture)
        }));

    private static string AuditAction(string? kind) => kind switch
    {
        nameof(SaleDraftOperation.Park) => AuditActions.SaleDraftParked,
        nameof(SaleDraftOperation.Resume) => AuditActions.SaleDraftResumed,
        nameof(SaleDraftOperation.Discard) => AuditActions.SaleDraftDiscarded,
        nameof(SaleDraftOperation.Clear) => AuditActions.SaleDraftCleared,
        nameof(SaleDraftOperation.ReviewTotals) => AuditActions.SaleDraftReviewed,
        _ => AuditActions.SaleDraftUpdated
    };

    private static Result<SaleRegisterView> Stale() =>
        Result<SaleRegisterView>.Conflict("This sale changed in another tab. Review the latest ticket and try again.");
}
