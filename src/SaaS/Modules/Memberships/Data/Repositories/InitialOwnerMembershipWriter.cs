using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Memberships.Data.Repositories;

public sealed class InitialOwnerMembershipWriter(MembershipsDbContext dbContext) : IInitialOwnerMembershipWriter
{
    public async Task AddAsync(Guid tenantId, string ownerId, DateTime now, SharedRelationalTransaction transaction,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        dbContext.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = ownerId,
            Role = MembershipRole.Owner.ToString(),
            Status = MembershipStatus.Active.ToString(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsActiveOwnerAsync(Guid tenantId, string ownerId, SharedRelationalTransaction transaction,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        return await dbContext.Memberships.AnyAsync(
            item => item.TenantId == tenantId && item.UserId == ownerId &&
                item.Role == MembershipRole.Owner.ToString() && item.Status == MembershipStatus.Active.ToString(),
            cancellationToken);
    }
}
