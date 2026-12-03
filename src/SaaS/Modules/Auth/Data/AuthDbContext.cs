using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;
using SaaS.Modules.Auth.Data.Entities;

namespace SaaS.Modules.Auth.Data;

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options)
    : IdentityDbContext<AuthUserEntity, AuthRoleEntity, string>(options)
{
    public DbSet<VerificationEmailDeliveryEntity> VerificationEmailDeliveries =>
        Set<VerificationEmailDeliveryEntity>();

    public DbSet<OpenIddictEntityFrameworkCoreApplication> Applications =>
        Set<OpenIddictEntityFrameworkCoreApplication>();

    public DbSet<OpenIddictEntityFrameworkCoreAuthorization> Authorizations =>
        Set<OpenIddictEntityFrameworkCoreAuthorization>();

    public DbSet<OpenIddictEntityFrameworkCoreScope> Scopes =>
        Set<OpenIddictEntityFrameworkCoreScope>();

    public DbSet<OpenIddictEntityFrameworkCoreToken> Tokens =>
        Set<OpenIddictEntityFrameworkCoreToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseOpenIddict();

        builder.Entity<AuthUserEntity>(entity =>
        {
            entity.Property(user => user.Email).IsRequired();
            entity.Property(user => user.NormalizedEmail).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(user => user.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail)
                .HasDatabaseName("EmailIndex")
                .IsUnique();
        });

        builder.Entity<VerificationEmailDeliveryEntity>(entity =>
        {
            entity.ToTable("AuthVerificationEmailDeliveries");
            entity.Property(delivery => delivery.Id).HasMaxLength(32);
            entity.Property(delivery => delivery.LockToken)
                .HasMaxLength(32)
                .IsConcurrencyToken();
            entity.Property(delivery => delivery.CompletionStatus).HasMaxLength(32);
            entity.HasOne(delivery => delivery.User)
                .WithMany()
                .HasForeignKey(delivery => delivery.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(delivery => delivery.UserId)
                .IsUnique()
                .HasFilter("\"CompletedAtUtc\" IS NULL");
            entity.HasIndex(delivery => new
            {
                delivery.CompletedAtUtc,
                delivery.NextAttemptAtUtc,
                delivery.LockedUntilUtc
            });
        });
    }
}
