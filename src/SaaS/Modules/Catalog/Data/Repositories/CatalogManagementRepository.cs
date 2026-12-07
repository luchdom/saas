using System.Data;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SaaS.Modules.Audit;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Modules.Catalog.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Catalog.Data.Repositories;

internal sealed class CatalogManagementRepository(
    CatalogDbContext dbContext,
    CatalogMutationAuthorization authorization,
    IAuditEventWriter auditWriter,
    TimeProvider timeProvider) : ICatalogManagementRepository
{
    private const long CatalogCreateLockSeed = 0x43415441;

    public async Task<IReadOnlyList<CatalogTaxRate>> ListRatesAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await dbContext.TaxRates.AsNoTracking()
            .Where(rate => rate.TenantId == tenantId)
            .OrderBy(rate => rate.Name).ThenBy(rate => rate.Id)
            .Select(rate => new CatalogTaxRate(rate.Id, rate.Name, rate.Rate))
            .ToListAsync(cancellationToken);

    public Task<Result<CatalogTaxRate>> CreateRateAsync(CatalogManager manager, string name, decimal rate,
        CancellationToken cancellationToken) =>
        WriteAsync(manager, AuditActions.CatalogTaxRateRegistered, _ =>
        {
            var entity = new CatalogTaxRateEntity
            {
                TenantId = manager.TenantId,
                Id = Guid.NewGuid(),
                Name = name,
                NormalizedName = name.ToUpperInvariant(),
                Rate = rate
            };
            dbContext.TaxRates.Add(entity);
            return Task.FromResult(Result<CatalogTaxRate>.Created(new CatalogTaxRate(entity.Id, name, rate)));
        }, cancellationToken);

    public Task<Result<CatalogItem>> CreateItemAsync(CatalogManager manager, Guid requestId, CatalogItemInput item,
        CancellationToken cancellationToken) =>
        WriteAsync(manager, AuditActions.CatalogItemCreated, async token =>
        {
            // The item ID retains the creation intent even after archive. Lock it until the item and audit commit.
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({requestId.ToString("N")}, {CatalogCreateLockSeed}))", token);
            var existing = await dbContext.CatalogItems.AsNoTracking().Include(entry => entry.TaxRate)
                .SingleOrDefaultAsync(entry => entry.TenantId == manager.TenantId && entry.Id == requestId, token);
            if (existing is not null)
                return ReplayCreation(manager, item, existing);

            var saved = await BuildItemAsync(manager, item, requestId, existing: null, token);
            if (!saved.IsSuccess)
                return saved;

            dbContext.CatalogItems.Add(CatalogItemDataMapper.ToEntity(saved.Value));
            return Result<CatalogItem>.Created(saved.Value);
        }, cancellationToken);

    public Task<Result<CatalogItem>> UpdateItemAsync(CatalogManager manager, Guid id, long expectedVersion,
        CatalogItemInput item, CancellationToken cancellationToken) =>
        WriteAsync(manager, AuditActions.CatalogItemUpdated, async token =>
        {
            var entity = await FindItemAsync(manager.TenantId, id, token);
            if (entity is null)
                return Result<CatalogItem>.NotFound();
            if (entity.Version != expectedVersion)
                return Stale<CatalogItem>();
            if (!string.Equals(item.Type, entity.Type, StringComparison.OrdinalIgnoreCase))
                return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("type", "An item's category cannot change."));

            var saved = await BuildItemAsync(manager, item, id, CatalogItemDataMapper.ToModel(entity), token);
            if (!saved.IsSuccess)
                return saved;

            CatalogItemDataMapper.Apply(entity, saved.Value);
            entity.Version = saved.Value.Version;
            return saved;
        }, cancellationToken);

    public Task<Result<CatalogItem>> ArchiveItemAsync(CatalogManager manager, Guid id, long expectedVersion,
        CancellationToken cancellationToken) =>
        WriteAsync(manager, AuditActions.CatalogItemArchived, async token =>
        {
            var entity = await FindItemAsync(manager.TenantId, id, token);
            if (entity is null)
                return Result<CatalogItem>.NotFound();
            if (entity.Version != expectedVersion)
                return Stale<CatalogItem>();

            entity.IsActive = false;
            entity.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            entity.Version++;
            return Result<CatalogItem>.Success(CatalogItemDataMapper.ToModel(entity));
        }, cancellationToken);

    private Task<CatalogItemEntity?> FindItemAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
        dbContext.CatalogItems.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == id &&
            item.IsActive && item.Currency == "BRL" && (item.Type == "Product" || item.Type == "Service"), cancellationToken);

    private static Result<CatalogItem> ReplayCreation(CatalogManager manager, CatalogItemInput input, CatalogItemEntity item)
    {
        if (item is not { IsActive: true, Version: 1, Currency: "BRL", TaxRateId: not null })
            return CreationConflict<CatalogItem>();

        var previousInput = new CatalogItemInput(item.Type, item.Name, item.DisplayAmount, item.TaxRateId,
            item.Brand, item.StockQuantity, item.DurationMinutes, item.Icon, item.TileColor);
        if (previousInput != Normalize(input))
            return CreationConflict<CatalogItem>();

        var saved = CatalogItemDataMapper.ToModel(item);
        return Result<CatalogItem>.Success(saved with { PayablePrice = CatalogPricing.PayablePrice(saved, manager.PricesIncludeTax) });
    }

    private static CatalogItemInput Normalize(CatalogItemInput input)
    {
        var type = CatalogItemTypeParser.ParseRequired(input.Type);
        return input with
        {
            Type = type.ToString(),
            Name = input.Name!.Trim(),
            Brand = type == CatalogItemType.Product ? CatalogManagementRules.Optional(input.Brand) : null
        };
    }

    private async Task<Result<CatalogItem>> BuildItemAsync(CatalogManager manager, CatalogItemInput input,
        Guid id, CatalogItem? existing, CancellationToken cancellationToken)
    {
        var rate = await dbContext.TaxRates.AsNoTracking().SingleOrDefaultAsync(
            taxRate => taxRate.TenantId == manager.TenantId && taxRate.Id == input.TaxRateId, cancellationToken);
        if (rate is null)
            return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("taxRateId", "Choose a tax rate for this shop."));

        var payablePrice = CatalogPricing.PayablePrice(input.Price, rate.Rate, manager.PricesIncludeTax);
        if (payablePrice > CatalogItemRules.MaximumDisplayAmount)
            return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("price", "Price with tax cannot exceed R$1,000,000."));

        var normalized = Normalize(input);
        var type = CatalogItemTypeParser.ParseRequired(normalized.Type);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var metadata = type == CatalogItemType.Service ? $"{input.DurationMinutes} min" : normalized.Brand;
        return Result<CatalogItem>.Success(new CatalogItem(id, manager.TenantId, type,
            normalized.Name!, existing?.Description, input.Price, "BRL", existing?.ImageUrl, metadata,
            existing?.IsAvailable ?? true, true, existing?.CreatedAtUtc ?? now, now)
        {
            TaxRate = rate.Rate,
            TaxRateId = rate.Id,
            PayablePrice = payablePrice,
            Brand = normalized.Brand,
            StockQuantity = input.StockQuantity,
            DurationMinutes = input.DurationMinutes,
            Icon = input.Icon,
            TileColor = input.TileColor,
            Version = existing is null ? 1 : existing.Version + 1
        });
    }

    private async Task<Result<T>> WriteAsync<T>(CatalogManager manager, string action,
        Func<CancellationToken, Task<Result<T>>> write, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            var shared = new SharedRelationalTransaction(dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
            if (!await authorization.CanManageAsync(manager, shared, cancellationToken))
                return Result<T>.Forbidden();

            var result = await write(cancellationToken);
            if (!result.IsSuccess || !dbContext.ChangeTracker.HasChanges())
                return result;

            await dbContext.SaveChangesAsync(cancellationToken);
            await auditWriter.WriteAsync(new AuditEvent(Guid.NewGuid(), manager.UserId, null, manager.TenantId,
                action, AuditOutcome.Succeeded, manager.CorrelationId, timeProvider.GetUtcNow()), shared, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Stale<T>();
        }
        catch (DbUpdateException exception) when (action == AuditActions.CatalogItemCreated &&
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "PK_catalog_items" })
        {
            dbContext.ChangeTracker.Clear();
            return CreationConflict<T>();
        }
        catch (DbUpdateException exception) when (action == AuditActions.CatalogTaxRateRegistered &&
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_catalog_tax_rates_tenant_id_normalized_name" })
        {
            return Result<T>.Conflict("This shop already has a tax rate with that name.");
        }
    }

    private static Result<T> Stale<T>() => Result<T>.Conflict("This item changed. Reload Catalog before trying again.");

    private static Result<T> CreationConflict<T>() =>
        Result<T>.Conflict("This creation request was already used. Reload Catalog before trying again.");
}
