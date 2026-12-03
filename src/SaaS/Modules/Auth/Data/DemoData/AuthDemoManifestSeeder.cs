using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Auth.Data.DemoData;

/// <summary>Reconciles only the Identity records explicitly owned by the validated published-demo manifest.</summary>
public sealed class AuthDemoManifestSeeder(
    AuthDbContext dbContext,
    UserManager<AuthUserEntity> userManager,
    RoleManager<AuthRoleEntity> roleManager,
    IOptionsMonitor<DemoModeOptions> demoModeOptions) : IPublishedDemoManifestSeeder
{
    private AuthSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (!demoModeOptions.CurrentValue.Enabled)
        {
            seedPlan = AuthSeedPlan.Disabled(manifest);
            return;
        }

        var options = demoModeOptions.CurrentValue;
        if (!DemoModeOptions.HasValidPassword(options.Password))
        {
            throw new InvalidOperationException("Published demo mode requires a valid externally configured password.");
        }

        seedPlan = (await BuildAndValidatePlanAsync(manifest, cancellationToken)) with
        {
            Manifest = manifest,
            Password = options.Password,
            Enabled = true
        };
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var plan = GetPlan(manifest);
        if (!plan.Enabled)
        {
            return;
        }

        foreach (var role in plan.MissingRoles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureSucceeded(await roleManager.CreateAsync(new AuthRoleEntity
            {
                Id = role.Id,
                Name = role.Name
            }));
        }

        foreach (var profile in plan.Profiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = profile.ExistingUser;
            if (user is null)
            {
                user = new AuthUserEntity
                {
                    Id = profile.Definition.UserId,
                    UserName = profile.Definition.Email,
                    Email = profile.Definition.Email
                };
                ApplyMutableFields(user, profile.Definition, profile.Status);
                EnsureSucceeded(await userManager.CreateAsync(user, plan.Password!));
            }
            else
            {
                user = ResolveTrackedUser(user);
                var changed = ApplyMutableFields(user, profile.Definition, profile.Status);
                var passwordResult = user.PasswordHash is null
                    ? PasswordVerificationResult.Failed
                    : userManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, plan.Password!);
                if (passwordResult == PasswordVerificationResult.Failed)
                {
                    user.PasswordHash = userManager.PasswordHasher.HashPassword(user, plan.Password!);
                    user.SecurityStamp = Guid.NewGuid().ToString("N");
                    changed = true;
                }

                if (changed)
                {
                    EnsureSucceeded(await userManager.UpdateAsync(user));
                }
            }

            if (profile.RequiresRoleAssignment)
            {
                EnsureSucceeded(await userManager.AddToRoleAsync(user, profile.Definition.PlatformRole));
            }
        }
    }

    public async Task SeedAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        await PreflightAsync(manifest, cancellationToken);
        await ApplyAsync(manifest, cancellationToken);
    }

    private async Task<AuthSeedPlan> BuildAndValidatePlanAsync(
        PublishedDemoManifest manifest,
        CancellationToken cancellationToken)
    {
        var roles = manifest.PlatformRoles
            .ToDictionary(role => role.Name, StringComparer.Ordinal);
        var profiles = manifest.Profiles
            .Select(profile => new AuthSeedProfile(
                profile,
                userManager.NormalizeEmail(profile.Email),
                userManager.NormalizeName(profile.Email),
                ParseAccountStatus(profile.Status)))
            .ToArray();

        foreach (var profile in profiles)
        {
            if (!roles.ContainsKey(profile.Definition.PlatformRole))
            {
                throw new InvalidOperationException("A demo profile references an undeclared platform role.");
            }
        }

        var profileIds = profiles.Select(profile => profile.Definition.UserId).ToArray();
        var normalizedEmails = profiles.Select(profile => profile.NormalizedEmail).ToArray();
        var normalizedUserNames = profiles.Select(profile => profile.NormalizedUserName).ToArray();
        var roleIds = roles.Values.Select(role => role.Id).ToArray();
        var roleNames = roles.Values.Select(role => role.Name).ToArray();
        var normalizedRoleNames = roles.Values.Select(role => roleManager.NormalizeKey(role.Name)).ToArray();

        var existingUsers = await dbContext.Users
            .AsNoTracking()
            .Where(user => profileIds.Contains(user.Id) ||
                normalizedEmails.Contains(user.NormalizedEmail!) ||
                normalizedUserNames.Contains(user.NormalizedUserName!))
            .ToListAsync(cancellationToken);
        var existingRoles = await dbContext.Roles
            .AsNoTracking()
            .Where(role => roleIds.Contains(role.Id) || roleNames.Contains(role.Name!) ||
                normalizedRoleNames.Contains(role.NormalizedName!))
            .ToListAsync(cancellationToken);
        var existingAssignments = await dbContext.UserRoles
            .AsNoTracking()
            .Where(assignment => profileIds.Contains(assignment.UserId))
            .ToListAsync(cancellationToken);

        var rolesById = existingRoles.ToDictionary(role => role.Id, StringComparer.Ordinal);
        var missingRoles = new List<PublishedDemoPlatformRole>();
        foreach (var role in roles.Values)
        {
            var normalizedName = roleManager.NormalizeKey(role.Name);
            if (rolesById.TryGetValue(role.Id, out var existingRole))
            {
                if (!string.Equals(existingRole.Name, role.Name, StringComparison.Ordinal) ||
                    !string.Equals(existingRole.NormalizedName, normalizedName, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("A deterministic demo platform role conflicts with an existing role.");
                }
            }
            else
            {
                missingRoles.Add(role);
            }

            if (existingRoles.Any(existingRole =>
                    !string.Equals(existingRole.Id, role.Id, StringComparison.Ordinal) &&
                    (string.Equals(existingRole.Name, role.Name, StringComparison.Ordinal) ||
                     string.Equals(existingRole.NormalizedName, normalizedName, StringComparison.Ordinal))))
            {
                throw new InvalidOperationException("A demo platform role name is already owned by another role.");
            }
        }

        var existingUsersById = existingUsers.ToDictionary(user => user.Id, StringComparer.Ordinal);
        var plannedProfiles = new List<PlannedProfile>(profiles.Length);
        foreach (var profile in profiles)
        {
            existingUsersById.TryGetValue(profile.Definition.UserId, out var existingUser);
            var alternateKeyConflict = existingUsers.Any(user =>
                !string.Equals(user.Id, profile.Definition.UserId, StringComparison.Ordinal) &&
                (string.Equals(user.NormalizedEmail, profile.NormalizedEmail, StringComparison.Ordinal) ||
                 string.Equals(user.NormalizedUserName, profile.NormalizedUserName, StringComparison.Ordinal)));
            if (alternateKeyConflict)
            {
                throw new InvalidOperationException("A demo account email or user name is already owned by another account.");
            }

            if (existingUser is not null &&
                (!string.Equals(existingUser.Email, profile.Definition.Email, StringComparison.Ordinal) ||
                 !string.Equals(existingUser.NormalizedEmail, profile.NormalizedEmail, StringComparison.Ordinal) ||
                 !string.Equals(existingUser.UserName, profile.Definition.Email, StringComparison.Ordinal) ||
                 !string.Equals(existingUser.NormalizedUserName, profile.NormalizedUserName, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("A deterministic demo account conflicts with immutable identity fields.");
            }

            var expectedRoleId = roles[profile.Definition.PlatformRole].Id;
            var assignments = existingAssignments
                .Where(assignment => string.Equals(assignment.UserId, profile.Definition.UserId, StringComparison.Ordinal))
                .ToArray();
            if (assignments.Length > 1 ||
                (assignments.Length == 1 && !string.Equals(assignments[0].RoleId, expectedRoleId, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("A demo account has an unexpected platform role assignment.");
            }

            plannedProfiles.Add(new PlannedProfile(profile.Definition, profile.Status, existingUser, assignments.Length == 0));
        }

        return new AuthSeedPlan(null, null, false, missingRoles, plannedProfiles);
    }

    private AuthSeedPlan GetPlan(PublishedDemoManifest manifest) =>
        seedPlan is { } plan && ReferenceEquals(plan.Manifest, manifest)
            ? plan
            : throw new InvalidOperationException("The demo Identity seed plan must be preflighted before it can be applied.");

    private AuthUserEntity ResolveTrackedUser(AuthUserEntity detachedUser) =>
        dbContext.Users.Local.SingleOrDefault(user => user.Id == detachedUser.Id)
            ?? dbContext.Attach(detachedUser).Entity;

    private static bool ApplyMutableFields(
        AuthUserEntity user,
        PublishedDemoProfile profile,
        AuthAccountStatus status)
    {
        var changed = user.DisplayName != profile.DisplayName ||
            user.Status != status ||
            !user.EmailConfirmed ||
            !user.LockoutEnabled ||
            user.LockoutEnd is not null ||
            user.AccessFailedCount != 0;

        user.DisplayName = profile.DisplayName;
        user.Status = status;
        user.EmailConfirmed = true;
        user.LockoutEnabled = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        return changed;
    }

    private static AuthAccountStatus ParseAccountStatus(string value) =>
        Enum.TryParse<AuthAccountStatus>(value, ignoreCase: false, out var status)
            ? status
            : throw new InvalidOperationException("A demo profile has an unsupported account status.");

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Demo account seeding failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }

    private sealed record AuthSeedProfile(
        PublishedDemoProfile Definition,
        string? NormalizedEmail,
        string? NormalizedUserName,
        AuthAccountStatus Status);

    private sealed record PlannedProfile(
        PublishedDemoProfile Definition,
        AuthAccountStatus Status,
        AuthUserEntity? ExistingUser,
        bool RequiresRoleAssignment);

    private sealed record AuthSeedPlan(
        PublishedDemoManifest? Manifest,
        string? Password,
        bool Enabled,
        IReadOnlyList<PublishedDemoPlatformRole> MissingRoles,
        IReadOnlyList<PlannedProfile> Profiles)
    {
        public static AuthSeedPlan Disabled(PublishedDemoManifest manifest) => new(manifest, null, false, [], []);
    }
}
