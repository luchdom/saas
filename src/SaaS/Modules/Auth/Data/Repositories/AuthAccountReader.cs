using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Memberships;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Auth.Data.Repositories;

public sealed class AuthAccountReader(
    AuthDbContext dbContext,
    ILookupNormalizer lookupNormalizer,
    TimeProvider timeProvider) : IAuthAccountReader, IMembershipAccountReader
{
    public async Task LockAuthorityAsync(
        SharedRelationalTransaction transaction,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "AspNetUserRoles" IN SHARE MODE""",
            cancellationToken);
    }

    public async Task<AuthAccountAccess?> GetByIdAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roleNames = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                select role.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return new AuthAccountAccess(user.ToModel(), ResolvePlatformRole(roleNames));
    }

    public async Task<IReadOnlyList<AuthAccountAccess>> ListByIdsAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Select(userId => userId.Trim())
            .Distinct(StringComparer.Ordinal)
            .Take(100)
            .ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken);
        var assignments = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where ids.Contains(userRole.UserId)
                select new { userRole.UserId, role.Name })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var rolesByUser = assignments
            .GroupBy(assignment => assignment.UserId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(assignment => assignment.Name).ToList(),
                StringComparer.Ordinal);

        return users
            .Select(user => new AuthAccountAccess(
                user.ToModel(),
                ResolvePlatformRole(rolesByUser.GetValueOrDefault(user.Id) ?? [])))
            .ToList();
    }

    public async Task<MembershipAccount?> GetByIdAsync(
        string userId,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        var user = lockForShare
            ? await dbContext.Users.FromSqlInterpolated(
                    $"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR SHARE")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken)
            : await dbContext.Users.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        return user is null ? null : await ToMembershipAccountAsync(user, lockForShare, cancellationToken);
    }

    public async Task<MembershipAccount?> GetByEmailAsync(
        string email,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        var normalizedEmail = lookupNormalizer.NormalizeEmail(email.Trim());
        var user = lockForShare
            ? await dbContext.Users.FromSqlInterpolated(
                    $"SELECT * FROM \"AspNetUsers\" WHERE \"NormalizedEmail\" = {normalizedEmail} FOR SHARE")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken)
            : await dbContext.Users.AsNoTracking()
                .SingleOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail, cancellationToken);
        return user is null ? null : await ToMembershipAccountAsync(user, lockForShare, cancellationToken);
    }

    public async Task<MembershipAccountSearchResult> SearchUserIdsAsync(
        IReadOnlyCollection<string> tenantUserIds,
        string search,
        int limit,
        CancellationToken cancellationToken)
    {
        var ids = tenantUserIds.Distinct(StringComparer.Ordinal).Take(5000).ToArray();
        if (ids.Length == 0)
        {
            return new MembershipAccountSearchResult([], false);
        }

        var normalizedEmail = lookupNormalizer.NormalizeEmail(search.Trim());
        var normalizedName = search.Trim().ToLowerInvariant();
        var matches = await dbContext.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id) &&
                (user.NormalizedEmail!.Contains(normalizedEmail) || user.DisplayName.ToLower().Contains(normalizedName)))
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Select(user => user.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);
        return new MembershipAccountSearchResult(matches.Take(limit).ToList(), matches.Count > limit);
    }

    private async Task<MembershipAccount> ToMembershipAccountAsync(
        AuthUserEntity user,
        bool lockRoleAssignments,
        CancellationToken cancellationToken)
    {
        var assignments = lockRoleAssignments
            ? await dbContext.UserRoles.FromSqlInterpolated(
                    $"SELECT * FROM \"AspNetUserRoles\" WHERE \"UserId\" = {user.Id} FOR SHARE")
                .AsNoTracking()
                .ToListAsync(cancellationToken)
            : await dbContext.UserRoles.AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync(cancellationToken);
        var roleIds = assignments.Select(item => item.RoleId).ToArray();
        var roleNames = await dbContext.Roles.AsNoTracking()
            .Where(role => roleIds.Contains(role.Id))
            .Select(role => role.Name)
            .ToListAsync(cancellationToken);
        var model = user.ToModel();
        return new MembershipAccount(
            model.Id,
            model.Email,
            model.DisplayName,
            ResolvePlatformRole(roleNames),
            model.CanSignIn(timeProvider.GetUtcNow()),
            user.EmailConfirmed);
    }

    private static PlatformRole? ResolvePlatformRole(IReadOnlyCollection<string?> roleNames) => roleNames.Count switch
    {
        0 => PlatformRole.User,
        1 when Enum.TryParse<PlatformRole>(roleNames.Single(), true, out var parsed) && Enum.IsDefined(parsed) => parsed,
        _ => null
    };
}
