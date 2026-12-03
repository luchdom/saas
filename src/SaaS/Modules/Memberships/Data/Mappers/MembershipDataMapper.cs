using SaaS.Modules.Memberships.Data.Entities;

namespace SaaS.Modules.Memberships.Data.Mappers;

public static class MembershipDataMapper
{
    public static Membership? ToModel(MembershipEntity entity)
    {
        if (!Enum.TryParse<MembershipRole>(entity.Role, true, out var role) || !Enum.IsDefined(role) ||
            !Enum.TryParse<MembershipStatus>(entity.Status, true, out var status) || !Enum.IsDefined(status))
        {
            return null;
        }

        return new Membership(
            entity.Id,
            entity.TenantId,
            entity.UserId,
            role,
            status,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc,
            entity.Version);
    }
}
