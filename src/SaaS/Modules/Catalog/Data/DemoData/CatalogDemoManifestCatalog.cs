using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Catalog.Data.DemoData;

public interface ICatalogDemoManifestCatalog { CatalogDemoManifest Load(); }

/// <summary>Loads compile-time-owned fictional catalog seed data only; it has no network or provider dependency.</summary>
public sealed class CatalogDemoManifestCatalog : ICatalogDemoManifestCatalog
{
    internal const string ResourceName = "SaaS.Modules.Catalog.Data.DemoData.Manifests.catalog.v1.json";
    private readonly Lazy<CatalogDemoManifest> manifest;
    public CatalogDemoManifestCatalog() : this(typeof(CatalogDemoManifestCatalog).Assembly) { }
    internal CatalogDemoManifestCatalog(Assembly assembly) => manifest = new(() => LoadEmbedded(assembly), LazyThreadSafetyMode.ExecutionAndPublication);
    public CatalogDemoManifest Load() => manifest.Value;

    public static CatalogDemoManifest Parse(string resourceName, string json)
    {
        try
        {
            var raw = JsonSerializer.Deserialize<RawManifest>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })
                ?? throw new JsonException("The manifest must be an object.");
            var errors = new List<PublishedDemoManifestValidationError>();
            if (!string.Equals(raw.SchemaVersion, CatalogDemoManifest.SchemaVersion, StringComparison.Ordinal)) errors.Add(new(resourceName, "$.schemaVersion", "Unsupported Catalog manifest schema version."));
            if (raw.Items is not { Count: > 0 }) errors.Add(new(resourceName, "$.items", "At least one catalog item is required."));
            var items = new List<PublishedDemoCatalogItem>();
            foreach (var (item, index) in (raw.Items ?? new List<RawItem>()).Select((value, index) => (value, index)))
            {
                var path = $"$.items[{index}]";
                if (!Guid.TryParse(item.Id, out var id)) errors.Add(new(resourceName, $"{path}.id", "A valid GUID is required."));
                if (!Guid.TryParse(item.TenantId, out var tenantId)) errors.Add(new(resourceName, $"{path}.tenantId", "A valid GUID is required."));
                if (!CatalogItemTypeParser.TryParse(item.Type, out var type)) errors.Add(new(resourceName, $"{path}.type", "Unsupported catalog type."));
                if (!DateTime.TryParse(item.CreatedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var created) || created.Kind != DateTimeKind.Utc) errors.Add(new(resourceName, $"{path}.createdAtUtc", "A UTC timestamp is required."));
                if (!DateTime.TryParse(item.UpdatedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var updated) || updated.Kind != DateTimeKind.Utc) errors.Add(new(resourceName, $"{path}.updatedAtUtc", "A UTC timestamp is required."));
                var invariantItem = new CatalogItem(id, tenantId, type, item.Name ?? string.Empty, item.Description, item.DisplayAmount,
                    item.Currency ?? string.Empty, item.ImageUrl, item.Metadata, item.IsAvailable, true, created, updated);
                foreach (var invariantError in CatalogItemRules.Validate(invariantItem))
                    errors.Add(new(resourceName, $"{path}.{invariantError.Field}", invariantError.Message));
                if (errors.All(error => !error.Path.StartsWith(path, StringComparison.Ordinal))) items.Add(new(id, tenantId, type, item.Name!, item.Description, item.DisplayAmount, item.Currency!, item.ImageUrl, item.Metadata, item.IsAvailable, created, updated));
            }
            if (items.GroupBy(item => item.Id).Any(group => group.Count() > 1)) errors.Add(new(resourceName, "$.items", "Duplicate catalog item ids are not allowed."));
            if (errors.Count > 0) throw new PublishedDemoManifestValidationException(errors);
            return new CatalogDemoManifest(items);
        }
        catch (PublishedDemoManifestValidationException) { throw; }
        catch (JsonException exception) { throw new PublishedDemoManifestValidationException([new(resourceName, "$", $"Invalid Catalog JSON: {exception.Message}")]); }
    }

    private static CatalogDemoManifest LoadEmbedded(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(ResourceName) ?? throw new PublishedDemoManifestValidationException([new(ResourceName, "$", "The required embedded Catalog manifest was not found.")]);
        using var reader = new StreamReader(stream);
        return Parse(ResourceName, reader.ReadToEnd());
    }

    private sealed class RawManifest { public string? SchemaVersion { get; init; } public List<RawItem>? Items { get; init; } }
    private sealed class RawItem { public string? Id { get; init; } public string? TenantId { get; init; } public string? Type { get; init; } public string? Name { get; init; } public string? Description { get; init; } public decimal? DisplayAmount { get; init; } public string? Currency { get; init; } public string? ImageUrl { get; init; } public string? Metadata { get; init; } public bool IsAvailable { get; init; } public string? CreatedAtUtc { get; init; } public string? UpdatedAtUtc { get; init; } }
}
