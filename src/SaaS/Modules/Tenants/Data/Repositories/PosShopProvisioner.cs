using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Modules.Tenants.Data.Mappers;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Tenants.Data.Repositories;

public sealed class PosShopProvisioner(
    TenantsDbContext dbContext,
    IMembershipAccountReader accountReader,
    IInitialOwnerMembershipWriter membershipWriter,
    IAuditEventWriter auditWriter,
    IPublishedDemoProfileCatalog demoProfiles,
    TimeProvider timeProvider) : IPosShopProvisioner
{
    private const long ProvisionSlugLockSeed = 0x504F5353;

    public async Task<ProvisionPosShopResult> ProvisionAsync(ProvisionPosShopOptions options, string correlationId,
        CancellationToken cancellationToken)
    {
        if (!options.IsValid())
        {
            return new("invalid_configuration");
        }

        // A replay waiting for the slug lock must see the previous command's commit.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);
        var shared = new SharedRelationalTransaction(dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
        await accountReader.LockAuthorityAsync(shared, cancellationToken);
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({options.TenantSlug}, {ProvisionSlugLockSeed}))",
            cancellationToken);

        var owner = await accountReader.GetByEmailAsync(options.OwnerEmail, shared, lockForShare: true, cancellationToken);
        if (owner is not { PlatformRole: PlatformRole.User, CanSignIn: true, EmailConfirmed: true } ||
            demoProfiles.IsPublishedDemoUser(owner.UserId))
        {
            return new("owner_unavailable");
        }

        var tenant = await dbContext.Tenants.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Slug == options.TenantSlug, cancellationToken);
        if (tenant is not null)
        {
            return await ResolveReplayAsync(tenant, owner.UserId, options, shared, cancellationToken);
        }

        var now = timeProvider.GetUtcNow();
        var tenantId = Guid.NewGuid();
        dbContext.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Name = options.TenantName,
            Slug = options.TenantSlug,
            Status = TenantStatus.Active.ToString(),
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        });
        var shop = new PosShopEntity
        {
            TenantId = tenantId,
            LocationId = Guid.NewGuid(),
            LocationName = options.LocationName,
            RegisterId = Guid.NewGuid(),
            RegisterName = options.RegisterName,
            PricesIncludeTax = options.PricesIncludeTax,
            InitialOwnerUserId = owner.UserId
        };
        dbContext.PosShops.Add(shop);
        await dbContext.SaveChangesAsync(cancellationToken);

        await membershipWriter.AddAsync(tenantId, owner.UserId, now.UtcDateTime, shared, cancellationToken);
        await auditWriter.WriteAsync(new AuditEvent(Guid.NewGuid(), null, owner.UserId, tenantId,
            AuditActions.PosShopProvisioned, AuditOutcome.Succeeded, correlationId, now), shared, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new("created", PosShopDataMapper.ToModel(shop));
    }

    private async Task<ProvisionPosShopResult> ResolveReplayAsync(TenantEntity tenant, string ownerId,
        ProvisionPosShopOptions options, SharedRelationalTransaction transaction, CancellationToken cancellationToken)
    {
        var shop = await dbContext.PosShops.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenant.Id, cancellationToken);
        if (shop is null || tenant.Status != TenantStatus.Active.ToString() || tenant.Name != options.TenantName ||
            shop.InitialOwnerUserId != ownerId || shop.LocationName != options.LocationName ||
            shop.RegisterName != options.RegisterName || shop.PricesIncludeTax != options.PricesIncludeTax ||
            !await membershipWriter.IsActiveOwnerAsync(tenant.Id, ownerId, transaction, cancellationToken))
        {
            return new("conflict");
        }

        return new("already_configured", PosShopDataMapper.ToModel(shop));
    }
}
