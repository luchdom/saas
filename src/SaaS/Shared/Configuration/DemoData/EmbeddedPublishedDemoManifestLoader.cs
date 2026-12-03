using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SaaS.Shared.Configuration.DemoData;

public sealed class EmbeddedPublishedDemoManifestLoader : IPublishedDemoManifestLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly Lazy<PublishedDemoManifest> manifest;

    public EmbeddedPublishedDemoManifestLoader()
        : this(typeof(EmbeddedPublishedDemoManifestLoader).Assembly, PublishedDemoManifestResourceRegistry.Core)
    {
    }

    internal EmbeddedPublishedDemoManifestLoader(
        Assembly assembly,
        IReadOnlyList<PublishedDemoManifestResource> resources)
    {
        manifest = new Lazy<PublishedDemoManifest>(() => LoadCoreManifest(assembly, resources), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public PublishedDemoManifest Load() => manifest.Value;

    internal static PublishedDemoManifest Parse(string resourceName, string json)
    {
        var errors = new List<PublishedDemoManifestValidationError>();
        RawManifest? raw = null;

        try
        {
            using var document = JsonDocument.Parse(json);
            FindUnsafeJson(document.RootElement, "$", resourceName, errors);
            raw = JsonSerializer.Deserialize<RawManifest>(json, SerializerOptions);
            if (raw is null)
            {
                errors.Add(new(resourceName, "$", "The manifest must contain a JSON object."));
            }
        }
        catch (JsonException)
        {
            errors.Add(new(resourceName, "$", "The manifest is not valid strict JSON for the published demo schema."));
        }

        if (raw is not null)
        {
            Validate(raw, resourceName, errors);
        }

        if (errors.Count > 0)
        {
            throw new PublishedDemoManifestValidationException(errors);
        }

        return Map(raw!, resourceName);
    }

    private static PublishedDemoManifest LoadCoreManifest(Assembly assembly, IReadOnlyList<PublishedDemoManifestResource> resources)
    {
        var errors = new List<PublishedDemoManifestValidationError>();
        var manifests = new List<PublishedDemoManifest>();

        foreach (var resource in resources)
        {
            using var stream = assembly.GetManifestResourceStream(resource.Name);
            if (stream is null)
            {
                errors.Add(new(resource.Name, "$", "Required embedded resource was not found."));
                continue;
            }

            using var reader = new StreamReader(stream);
            try
            {
                manifests.Add(Parse(resource.Name, reader.ReadToEnd()));
            }
            catch (PublishedDemoManifestValidationException exception)
            {
                errors.AddRange(exception.Errors);
            }
        }

        if (errors.Count > 0)
        {
            throw new PublishedDemoManifestValidationException(errors);
        }

        if (manifests.Count != 1)
        {
            throw new PublishedDemoManifestValidationException(
                [new("published-demo", "$", "Exactly one core manifest is required.")]);
        }

        return manifests[0];
    }

    private static void Validate(RawManifest raw, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        if (!string.Equals(raw.SchemaVersion, PublishedDemoManifest.SchemaVersion, StringComparison.Ordinal))
        {
            errors.Add(new(resourceName, "$.schemaVersion", "Unsupported schema version."));
        }

        var roles = raw.PlatformRoles ?? [];
        var profiles = raw.Profiles ?? [];
        var tenants = raw.Tenants ?? [];
        var memberships = raw.Memberships ?? [];
        var subscriptions = raw.Subscriptions ?? [];

        Require(roles.Count > 0, "$.platformRoles", "At least one platform role is required.", resourceName, errors);
        Require(profiles.Count > 0, "$.profiles", "At least one profile is required.", resourceName, errors);
        Require(tenants.Count > 0, "$.tenants", "At least one tenant is required.", resourceName, errors);

        for (var index = 0; index < roles.Count; index++)
        {
            var role = roles[index];
            ValidateIdentifier(role.Id, $"$.platformRoles[{index}].id", resourceName, errors);
            Require(IsOneOf(role.Name, "User", "Support", "Admin"), $"$.platformRoles[{index}].name", "Unsupported platform role.", resourceName, errors);
        }

        for (var index = 0; index < profiles.Count; index++)
        {
            var profile = profiles[index];
            var path = $"$.profiles[{index}]";
            ValidateIdentifier(profile.UserId, $"{path}.userId", resourceName, errors);
            Require(IsValidEmail(profile.Email), $"{path}.email", "A valid email address is required.", resourceName, errors);
            ValidateText(profile.DisplayName, $"{path}.displayName", 100, resourceName, errors);
            Require(IsOneOf(profile.PlatformRole, "User", "Support", "Admin"), $"{path}.platformRole", "Unsupported platform role.", resourceName, errors);
            Require(IsOneOf(profile.Status, "Active", "Disabled"), $"{path}.status", "Unsupported account status.", resourceName, errors);
            if (profile.ShowInLoginSelector && profile.SelectorOrder is null)
                errors.Add(new(resourceName, $"{path}.selectorOrder", "A selector profile requires selectorOrder."));
            if (profile.ShowInLoginSelector && !string.Equals(profile.Status, "Active", StringComparison.Ordinal))
                errors.Add(new(resourceName, $"{path}.status", "A selector profile must be active."));
            if (!profile.ShowInLoginSelector && profile.SelectorOrder is not null)
                errors.Add(new(resourceName, $"{path}.selectorOrder", "A non-selector profile must not declare selectorOrder."));
            if (profile.SelectorOrder is <= 0)
                errors.Add(new(resourceName, $"{path}.selectorOrder", "selectorOrder must be positive."));
        }

        for (var index = 0; index < tenants.Count; index++)
        {
            var tenant = tenants[index];
            var path = $"$.tenants[{index}]";
            ValidateGuid(tenant.Id, $"{path}.id", resourceName, errors);
            ValidateText(tenant.Name, $"{path}.name", 160, resourceName, errors);
            Require(IsValidSlug(tenant.Slug), $"{path}.slug", "Slug must be lowercase kebab-case.", resourceName, errors);
            Require(IsOneOf(tenant.Status, "Active", "Inactive"), $"{path}.status", "Unsupported tenant status.", resourceName, errors);
            ValidateUtcDate(tenant.CreatedAtUtc, $"{path}.createdAtUtc", resourceName, errors);
            ValidateUtcDate(tenant.UpdatedAtUtc, $"{path}.updatedAtUtc", resourceName, errors);
            if (TryUtcDate(tenant.CreatedAtUtc, out var created) && TryUtcDate(tenant.UpdatedAtUtc, out var updated) && updated < created)
                errors.Add(new(resourceName, $"{path}.updatedAtUtc", "updatedAtUtc must not be before createdAtUtc."));
        }

        for (var index = 0; index < memberships.Count; index++)
        {
            var membership = memberships[index];
            var path = $"$.memberships[{index}]";
            ValidateGuid(membership.Id, $"{path}.id", resourceName, errors);
            ValidateGuid(membership.TenantId, $"{path}.tenantId", resourceName, errors);
            ValidateIdentifier(membership.UserId, $"{path}.userId", resourceName, errors);
            Require(IsOneOf(membership.Role, "Owner", "Admin", "Member"), $"{path}.role", "Unsupported tenant role.", resourceName, errors);
            ValidateUtcDate(membership.CreatedAtUtc, $"{path}.createdAtUtc", resourceName, errors);
        }

        for (var index = 0; index < subscriptions.Count; index++)
        {
            var subscription = subscriptions[index];
            var path = $"$.subscriptions[{index}]";
            ValidateGuid(subscription.Id, $"{path}.id", resourceName, errors);
            ValidateGuid(subscription.TenantId, $"{path}.tenantId", resourceName, errors);
            Require(string.Equals(subscription.Provider, "Local", StringComparison.Ordinal), $"{path}.provider", "Only the provider-free Local subscription is supported.", resourceName, errors);
            Require(string.IsNullOrWhiteSpace(subscription.ExternalCustomerId), $"{path}.externalCustomerId", "External customer IDs are not allowed.", resourceName, errors);
            Require(string.IsNullOrWhiteSpace(subscription.ExternalSubscriptionId), $"{path}.externalSubscriptionId", "External subscription IDs are not allowed.", resourceName, errors);
            ValidateText(subscription.PlanCode, $"{path}.planCode", 64, resourceName, errors);
            Require(IsOneOf(subscription.Status, "Incomplete", "Trialing", "Active", "PastDue", "Paused", "Unpaid", "Canceled"), $"{path}.status", "Unsupported subscription status.", resourceName, errors);
            ValidateUtcDate(subscription.CurrentPeriodStartUtc, $"{path}.currentPeriodStartUtc", resourceName, errors);
            ValidateUtcDate(subscription.CurrentPeriodEndUtc, $"{path}.currentPeriodEndUtc", resourceName, errors);
            ValidateUtcDate(subscription.CreatedAtUtc, $"{path}.createdAtUtc", resourceName, errors);
            ValidateUtcDate(subscription.UpdatedAtUtc, $"{path}.updatedAtUtc", resourceName, errors);
            if (TryUtcDate(subscription.CurrentPeriodStartUtc, out var start) && TryUtcDate(subscription.CurrentPeriodEndUtc, out var end) && end <= start)
                errors.Add(new(resourceName, $"{path}.currentPeriodEndUtc", "The current period end must be after its start."));
            if (TryUtcDate(subscription.CreatedAtUtc, out var created) && TryUtcDate(subscription.UpdatedAtUtc, out var updated) && updated < created)
                errors.Add(new(resourceName, $"{path}.updatedAtUtc", "updatedAtUtc must not be before createdAtUtc."));
        }

        ValidateDuplicates(roles, role => role.Id, "id", "$.platformRoles", resourceName, errors);
        ValidateDuplicates(roles, role => role.Name, "name", "$.platformRoles", resourceName, errors);
        ValidateDuplicates(profiles, profile => profile.UserId, "userId", "$.profiles", resourceName, errors);
        ValidateDuplicates(profiles, profile => profile.Email, "email", "$.profiles", resourceName, errors);
        ValidateDuplicates(tenants, tenant => tenant.Id, "id", "$.tenants", resourceName, errors);
        ValidateDuplicates(tenants, tenant => tenant.Slug, "slug", "$.tenants", resourceName, errors);
        ValidateDuplicates(memberships, membership => membership.Id, "id", "$.memberships", resourceName, errors);
        ValidateDuplicates(memberships, membership => $"{membership.TenantId}|{membership.UserId}", "tenantId/userId", "$.memberships", resourceName, errors);
        ValidateDuplicates(subscriptions, subscription => subscription.Id, "id", "$.subscriptions", resourceName, errors);

        var roleNames = roles.Select(role => role.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var profile in profiles.Where(profile => !string.IsNullOrWhiteSpace(profile.PlatformRole) && !roleNames.Contains(profile.PlatformRole)))
            errors.Add(new(resourceName, "$.profiles", "A profile references a missing platform role."));

        var users = profiles.Select(profile => profile.UserId).ToHashSet(StringComparer.Ordinal);
        var tenantIds = tenants.Where(tenant => Guid.TryParse(tenant.Id, out _)).Select(tenant => tenant.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var membership in memberships)
        {
            if (!users.Contains(membership.UserId)) errors.Add(new(resourceName, "$.memberships", "Membership references a missing profile."));
            if (!tenantIds.Contains(membership.TenantId)) errors.Add(new(resourceName, "$.memberships", "Membership references a missing tenant."));
        }
        foreach (var subscription in subscriptions)
            if (!tenantIds.Contains(subscription.TenantId)) errors.Add(new(resourceName, "$.subscriptions", "Subscription references a missing tenant."));

        var selectors = profiles.Where(profile => profile.ShowInLoginSelector).ToList();
        ValidateDuplicates(selectors, profile => profile.PlatformRole, "platformRole", "$.profiles", resourceName, errors);
        ValidateDuplicates(selectors, profile => profile.SelectorOrder?.ToString(CultureInfo.InvariantCulture), "selectorOrder", "$.profiles", resourceName, errors);
        var selectorRoles = selectors.OrderBy(profile => profile.SelectorOrder).Select(profile => profile.PlatformRole).ToArray();
        if (!selectorRoles.SequenceEqual(["User", "Support", "Admin"], StringComparer.Ordinal))
            errors.Add(new(resourceName, "$.profiles", "Selector profiles must be exactly User, Support, Admin in that order."));
    }

    private static PublishedDemoManifest Map(RawManifest raw, string resourceName) => new(
        raw.PlatformRoles!.Select(role => new PublishedDemoPlatformRole(role.Id!, role.Name!)).ToImmutableArray(),
        raw.Profiles!.Select(profile => new PublishedDemoProfile(profile.UserId!, profile.Email!, profile.DisplayName!, profile.PlatformRole!, profile.Status!, profile.ShowInLoginSelector, profile.SelectorOrder)).ToImmutableArray(),
        raw.Tenants!.Select(tenant => new PublishedDemoTenant(ParseGuid(tenant.Id!, resourceName), tenant.Name!, tenant.Slug!, tenant.Status!, ParseUtcDate(tenant.CreatedAtUtc!, resourceName), ParseUtcDate(tenant.UpdatedAtUtc!, resourceName))).ToImmutableArray(),
        raw.Memberships!.Select(membership => new PublishedDemoMembership(ParseGuid(membership.Id!, resourceName), ParseGuid(membership.TenantId!, resourceName), membership.UserId!, membership.Role!, ParseUtcDate(membership.CreatedAtUtc!, resourceName))).ToImmutableArray(),
        raw.Subscriptions!.Select(subscription => new PublishedDemoSubscription(ParseGuid(subscription.Id!, resourceName), ParseGuid(subscription.TenantId!, resourceName), subscription.Provider!, subscription.PlanCode!, subscription.Status!, ParseUtcDate(subscription.CurrentPeriodStartUtc!, resourceName), ParseUtcDate(subscription.CurrentPeriodEndUtc!, resourceName), subscription.CancelAtPeriodEnd, ParseUtcDate(subscription.CreatedAtUtc!, resourceName), ParseUtcDate(subscription.UpdatedAtUtc!, resourceName))).ToImmutableArray());

    private static void FindUnsafeJson(JsonElement element, string path, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) errors.Add(new(resourceName, path, "Duplicate JSON members are not allowed."));
                if (IsSecretLike(property.Name)) errors.Add(new(resourceName, path, "Secret-like JSON member names are not allowed."));
                FindUnsafeJson(property.Value, $"{path}.{property.Name}", resourceName, errors);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray()) FindUnsafeJson(item, $"{path}[{index++}]", resourceName, errors);
        }
        else if (element.ValueKind == JsonValueKind.String && IsSecretLike(element.GetString()))
        {
            errors.Add(new(resourceName, path, "Secret-like JSON values are not allowed."));
        }
    }

    private static bool IsSecretLike(string? value) => value is not null &&
        Regex.IsMatch(value, "password|secret|token|certificate|private[ _-]?key|connection[ _-]?string|authorization|credential|api[ _-]?key|access[ _-]?key|bearer\\s|(^|[^a-z])(sk|pk|tok|cus|sub)_[a-z0-9]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static void ValidateDuplicates<T>(IEnumerable<T> items, Func<T, string?> key, string name, string path, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        foreach (var duplicate in items.GroupBy(key, StringComparer.Ordinal).Where(group => !string.IsNullOrWhiteSpace(group.Key) && group.Count() > 1))
            errors.Add(new(resourceName, path, $"Duplicate {name} is not allowed."));
    }

    private static void ValidateGuid(string? value, string path, string resourceName, List<PublishedDemoManifestValidationError> errors) =>
        Require(Guid.TryParse(value, out _), path, "A valid GUID is required.", resourceName, errors);

    private static void ValidateUtcDate(string? value, string path, string resourceName, List<PublishedDemoManifestValidationError> errors) =>
        Require(TryUtcDate(value, out _), path, "An ISO-8601 UTC timestamp is required.", resourceName, errors);

    private static bool TryUtcDate(string? value, out DateTime dateTime) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dateTime) && dateTime.Kind == DateTimeKind.Utc;

    private static Guid ParseGuid(string value, string resourceName) => Guid.TryParse(value, out var parsed)
        ? parsed
        : throw new PublishedDemoManifestValidationException([new(resourceName, "$", "A validated GUID could not be mapped.")]);

    private static DateTime ParseUtcDate(string value, string resourceName) => TryUtcDate(value, out var parsed)
        ? parsed
        : throw new PublishedDemoManifestValidationException([new(resourceName, "$", "A validated timestamp could not be mapped.")]);

    private static void ValidateIdentifier(string? value, string path, string resourceName, List<PublishedDemoManifestValidationError> errors) =>
        Require(value is not null && Regex.IsMatch(value, "^[A-Za-z0-9][A-Za-z0-9-]{2,127}$", RegexOptions.CultureInvariant), path, "A deterministic identifier is required.", resourceName, errors);

    private static void ValidateText(string? value, string path, int maximumLength, string resourceName, List<PublishedDemoManifestValidationError> errors) =>
        Require(!string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength, path, $"A non-empty value no longer than {maximumLength} characters is required.", resourceName, errors);

    private static bool IsValidEmail(string? value) => value is not null && value.Length <= 254 &&
        Regex.IsMatch(value, "^[^@\\s]{1,64}@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+$", RegexOptions.CultureInvariant);

    private static bool IsValidSlug(string? value) => value is not null && value.Length is >= 3 and <= 80 &&
        Regex.IsMatch(value, "^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

    private static bool IsOneOf(string? value, params string[] allowed) => value is not null && allowed.Contains(value, StringComparer.Ordinal);

    private static void Require(bool condition, string path, string message, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        if (!condition) errors.Add(new(resourceName, path, message));
    }

    private sealed class RawManifest
    {
        public string? SchemaVersion { get; init; }
        public List<RawPlatformRole>? PlatformRoles { get; init; }
        public List<RawProfile>? Profiles { get; init; }
        public List<RawTenant>? Tenants { get; init; }
        public List<RawMembership>? Memberships { get; init; }
        public List<RawSubscription>? Subscriptions { get; init; }
    }

    private sealed class RawPlatformRole { public string? Id { get; init; } public string? Name { get; init; } }
    private sealed class RawProfile
    {
        public string? UserId { get; init; }
        public string? Email { get; init; }
        public string? DisplayName { get; init; }
        public string? PlatformRole { get; init; }
        public string? Status { get; init; }
        public bool ShowInLoginSelector { get; init; }
        public int? SelectorOrder { get; init; }
    }
    private sealed class RawTenant
    {
        public string? Id { get; init; }
        public string? Name { get; init; }
        public string? Slug { get; init; }
        public string? Status { get; init; }
        public string? CreatedAtUtc { get; init; }
        public string? UpdatedAtUtc { get; init; }
    }
    private sealed class RawMembership
    {
        public string? Id { get; init; }
        public string? TenantId { get; init; }
        public string? UserId { get; init; }
        public string? Role { get; init; }
        public string? CreatedAtUtc { get; init; }
    }
    private sealed class RawSubscription
    {
        public string? Id { get; init; }
        public string? TenantId { get; init; }
        public string? Provider { get; init; }
        public string? ExternalCustomerId { get; init; }
        public string? ExternalSubscriptionId { get; init; }
        public string? PlanCode { get; init; }
        public string? Status { get; init; }
        public string? CurrentPeriodStartUtc { get; init; }
        public string? CurrentPeriodEndUtc { get; init; }
        public bool CancelAtPeriodEnd { get; init; }
        public string? CreatedAtUtc { get; init; }
        public string? UpdatedAtUtc { get; init; }
    }
}
