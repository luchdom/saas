using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Staff.Data.DemoData;

public sealed class StaffDemoManifestCatalog
{
    internal const string ResourceName = "SaaS.Modules.Staff.Data.DemoData.Manifests.staff.v1.json";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly Lazy<IReadOnlyList<PublishedDemoStaff>> profiles = new(LoadEmbedded,
        LazyThreadSafetyMode.ExecutionAndPublication);

    public IReadOnlyList<PublishedDemoStaff> Load() => profiles.Value;

    public static IReadOnlyList<PublishedDemoStaff> Parse(string resourceName, string json)
    {
        StaffDemoManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<StaffDemoManifest>(json, JsonOptions);
        }
        catch (JsonException)
        {
            throw new PublishedDemoManifestValidationException([new(resourceName, "$", "Invalid Staff manifest JSON.")]);
        }

        var errors = new List<PublishedDemoManifestValidationError>();
        if (manifest?.SchemaVersion != "1")
            errors.Add(new(resourceName, "$.schemaVersion", "Unsupported Staff manifest schema version."));
        if (manifest?.Items is not { Count: > 0 } items)
        {
            errors.Add(new(resourceName, "$.items", "At least one staff fixture is required."));
            throw new PublishedDemoManifestValidationException(errors);
        }

        var keys = new HashSet<(Guid TenantId, Guid Id)>();
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var path = $"$.items[{index}]";
            if (item is null)
            {
                errors.Add(new(resourceName, path, "A staff fixture must be an object."));
                continue;
            }

            if (item.TenantId == Guid.Empty || item.Id == Guid.Empty)
                errors.Add(new(resourceName, path, "Non-empty tenant and staff identifiers are required."));
            if (!keys.Add((item.TenantId, item.Id)))
                errors.Add(new(resourceName, $"{path}.id", "Duplicate staff identifiers within a tenant are forbidden."));
            if (item.CreatedAtUtc.Kind != DateTimeKind.Utc)
                errors.Add(new(resourceName, $"{path}.createdAtUtc", "A UTC creation timestamp is required."));

            var details = new StaffDetails(item.FullName, item.Email, item.Phone, item.AvatarColor, item.Title);
            if (details != StaffRules.Normalize(details))
                errors.Add(new(resourceName, path, "Staff fixture details must use canonical formatting."));
            foreach (var error in StaffRules.Validate(details))
                errors.Add(new(resourceName, $"{path}.{error.Identifier}", error.ErrorMessage));
        }

        if (errors.Count > 0)
            throw new PublishedDemoManifestValidationException(errors);

        return items.ToImmutableArray();
    }

    private static IReadOnlyList<PublishedDemoStaff> LoadEmbedded()
    {
        using var stream = typeof(StaffDemoManifestCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new PublishedDemoManifestValidationException([new(ResourceName, "$", "The Staff manifest is missing.")]);
        using var reader = new StreamReader(stream);
        return Parse(ResourceName, reader.ReadToEnd());
    }
}
