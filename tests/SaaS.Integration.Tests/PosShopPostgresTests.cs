using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Audit.Data.Repositories;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Auth.Data.Repositories;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Repositories;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Modules.Tenants.Data.Repositories;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Persistence;

namespace SaaS.Integration.Tests;

public sealed class PosShopPostgresTests
{
    [Fact]
    public async Task Provisioning_is_atomic_and_serializes_requests_for_the_same_slug()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        var owner = await AddAccountAsync(connection);
        var otherOwner = await AddAccountAsync(connection);
        var shop = Options(owner.Email!);

        var concurrent = await Task.WhenAll(
            ProvisionAsync(connection, shop),
            ProvisionAsync(connection, shop),
            ProvisionAsync(connection, shop with { OwnerEmail = otherOwner.Email!, PricingMode = "inclusive" }));

        var created = Assert.Single(concurrent, result => result.Status == "created");
        var setup = Assert.IsType<PosShop>(created.Shop);
        var winningOwner = setup.PricesIncludeTax ? otherOwner : owner;
        var confirmedReplay = await ProvisionAsync(connection, shop with
        {
            OwnerEmail = winningOwner.Email!,
            PricingMode = setup.PricesIncludeTax ? "inclusive" : "exclusive"
        });
        Assert.Equal("already_configured", confirmedReplay.Status);
        Assert.Equal(setup, confirmedReplay.Shop);
        if (setup.PricesIncludeTax)
        {
            Assert.Equal(2, concurrent.Count(result => result.Status == "conflict"));
        }
        else
        {
            var replay = Assert.Single(concurrent, result => result.Status == "already_configured");
            Assert.Equal(setup, replay.Shop);
            Assert.Single(concurrent, result => result.Status == "conflict");
        }

        await using var tenants = new TenantsDbContext(OptionsFor<TenantsDbContext>(connection));
        await using var memberships = new MembershipsDbContext(OptionsFor<MembershipsDbContext>(connection));
        await using var audit = new AuditDbContext(OptionsFor<AuditDbContext>(connection));
        Assert.False(tenants.Database.HasPendingModelChanges());
        var tenant = await tenants.Tenants.SingleAsync(tenant => tenant.Slug == shop.TenantSlug);
        Assert.Equal(setup.TenantId, tenant.Id);
        Assert.Equal(shop.TenantName, tenant.Name);
        Assert.Equal(setup, await new PosShopReader(tenants).GetAsync(tenant.Id, CancellationToken.None));
        Assert.Null(await new PosShopReader(tenants).GetAsync(Guid.NewGuid(), CancellationToken.None));
        var membership = await memberships.Memberships.SingleAsync(item => item.TenantId == tenant.Id);
        Assert.Equal(winningOwner.Id, membership.UserId);
        Assert.Equal(MembershipRole.Owner.ToString(), membership.Role);
        Assert.Equal(MembershipStatus.Active.ToString(), membership.Status);
        var entry = await audit.AuditEvents.SingleAsync(item => item.TenantId == tenant.Id);
        Assert.Equal(AuditActions.PosShopProvisioned, entry.Action);
        Assert.Equal(winningOwner.Id, entry.TargetUserId);
        Assert.Null(entry.ActorUserId);
        Assert.Null(entry.Reason);
    }

    [Fact]
    public async Task Ineligible_owner_existing_slug_and_audit_failure_leave_no_partial_setup()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        var owner = await AddAccountAsync(connection);
        var unverified = await AddAccountAsync(connection, emailConfirmed: false);
        var locked = await AddAccountAsync(connection, lockoutEnd: DateTimeOffset.UtcNow.AddHours(1));
        var disabled = await AddAccountAsync(connection, status: AuthAccountStatus.Disabled);
        var admin = await AddAccountAsync(connection, admin: true);
        var shop = Options(owner.Email!);

        foreach (var account in new[] { unverified, locked, disabled, admin })
        {
            var result = await ProvisionAsync(connection, shop with { OwnerEmail = account.Email! });
            Assert.Equal("owner_unavailable", result.Status);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ProvisionAsync(connection, shop, new FailingAuditWriter()));
        await using var tenants = new TenantsDbContext(OptionsFor<TenantsDbContext>(connection));
        await using var memberships = new MembershipsDbContext(OptionsFor<MembershipsDbContext>(connection));
        Assert.False(await tenants.Tenants.AnyAsync(item => item.Slug == shop.TenantSlug));
        Assert.False(await tenants.PosShops.AnyAsync(item => item.InitialOwnerUserId == owner.Id));
        Assert.False(await memberships.Memberships.AnyAsync(item => item.UserId == owner.Id));

        var legacyTenant = new TenantEntity
        {
            Id = Guid.NewGuid(),
            Slug = shop.TenantSlug,
            Name = "Existing workspace",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        tenants.Tenants.Add(legacyTenant);
        await tenants.SaveChangesAsync();

        Assert.Equal("conflict", (await ProvisionAsync(connection, shop)).Status);
        Assert.Equal("Existing workspace",
            await tenants.Tenants.Where(item => item.Id == legacyTenant.Id).Select(item => item.Name).SingleAsync());
        Assert.Null(await new PosShopReader(tenants).GetAsync(legacyTenant.Id, CancellationToken.None));
        Assert.False(await memberships.Memberships.AnyAsync(item => item.TenantId == legacyTenant.Id));
    }

    [Fact]
    public async Task Tenant_migration_preserves_legacy_workspace_without_fabricating_register_settings()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        var schema = $"shop_upgrade_{Guid.NewGuid():N}";
        await using var admin = new NpgsqlConnection(connection);
        await admin.OpenAsync();
        await using var createSchema = new NpgsqlCommand($"CREATE SCHEMA \"{schema}\"", admin);
        await createSchema.ExecuteNonQueryAsync();

        try
        {
            var destination = new NpgsqlConnectionStringBuilder(connection) { SearchPath = schema };
            await using var db = new TenantsDbContext(OptionsFor<TenantsDbContext>(destination.ConnectionString));
            await db.GetService<IMigrator>().MigrateAsync("20260811105022_TransferMembershipOwnershipToMemberships");
            var tenantId = Guid.NewGuid();
            db.Tenants.Add(new TenantEntity
            {
                Id = tenantId,
                Slug = "legacy-shop",
                Name = "Legacy shop",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await db.Database.MigrateAsync();
            Assert.Equal("Legacy shop", await db.Tenants.Where(item => item.Id == tenantId)
                .Select(item => item.Name).SingleAsync());
            Assert.Null(await new PosShopReader(db).GetAsync(tenantId, CancellationToken.None));
            Assert.Contains("20261207150000_AddPosShops", await db.Database.GetAppliedMigrationsAsync());
        }
        finally
        {
            await using var dropSchema = new NpgsqlCommand($"DROP SCHEMA \"{schema}\" CASCADE", admin);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }

    private static ProvisionPosShopOptions Options(string email) => new()
    {
        TenantSlug = $"shop-{Guid.NewGuid():N}",
        TenantName = "Fictional shop",
        OwnerEmail = email,
        LocationName = "São Paulo",
        RegisterName = "Register 1",
        PricingMode = "exclusive"
    };

    private static async Task<ProvisionPosShopResult> ProvisionAsync(
        string connection, ProvisionPosShopOptions options, IAuditEventWriter? auditWriter = null)
    {
        await using var tenants = new TenantsDbContext(OptionsFor<TenantsDbContext>(connection));
        await using var auth = new AuthDbContext(OptionsFor<AuthDbContext>(connection));
        await using var memberships = new MembershipsDbContext(OptionsFor<MembershipsDbContext>(connection));
        await using var audit = new AuditDbContext(OptionsFor<AuditDbContext>(connection));
        var clock = TimeProvider.System;
        var provisioner = new PosShopProvisioner(
            tenants, new AuthAccountReader(auth, new UpperInvariantLookupNormalizer(), clock),
            new InitialOwnerMembershipWriter(memberships), auditWriter ?? new AuditEventWriter(audit),
            new PublishedDemoProfileCatalog(new StaticDemoManifestLoader()), clock);
        return await provisioner.ProvisionAsync(options, Guid.NewGuid().ToString("N"), CancellationToken.None);
    }

    private static async Task<AuthUserEntity> AddAccountAsync(
        string connection, bool emailConfirmed = true, DateTimeOffset? lockoutEnd = null,
        AuthAccountStatus status = AuthAccountStatus.Active, bool admin = false)
    {
        await using var db = new AuthDbContext(OptionsFor<AuthDbContext>(connection));
        var id = Guid.NewGuid().ToString("N");
        var email = $"{id}@example.test";
        var user = new AuthUserEntity
        {
            Id = id,
            UserName = email,
            Email = email,
            NormalizedUserName = email.ToUpperInvariant(),
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Fictional owner",
            EmailConfirmed = emailConfirmed,
            Status = status,
            LockoutEnd = lockoutEnd
        };
        db.Users.Add(user);
        if (admin)
        {
            var role = await db.Roles.SingleOrDefaultAsync(item => item.Name == PlatformRole.Admin.ToString());
            if (role is null)
            {
                role = new AuthRoleEntity
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = PlatformRole.Admin.ToString(),
                    NormalizedName = PlatformRole.Admin.ToString().ToUpperInvariant()
                };
                db.Roles.Add(role);
            }

            db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = role.Id });
        }

        await db.SaveChangesAsync();
        return user;
    }

    private static DbContextOptions<TContext> OptionsFor<TContext>(string connection) where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>().UseNpgsql(connection).Options;

    private sealed class StaticDemoManifestLoader : IPublishedDemoManifestLoader
    {
        public PublishedDemoManifest Load() => new([], [], [], [], []);
    }

    private sealed class FailingAuditWriter : IAuditEventWriter
    {
        public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Intentional fixture failure.");

        public Task WriteAsync(AuditEvent auditEvent, SharedRelationalTransaction transaction,
            CancellationToken cancellationToken) => throw new InvalidOperationException("Intentional fixture failure.");
    }
}
