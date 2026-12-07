using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Customers.Data.DemoData;

public sealed class CustomersDemoManifestCatalog : ICustomersDemoManifestCatalog
{
    internal const string ResourceName = "SaaS.Modules.Customers.Data.DemoData.Manifests.customers.v1.json";
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    private readonly Lazy<CustomersDemoManifest> manifest = new(LoadEmbedded);

    public CustomersDemoManifest Load() => manifest.Value;

    public static CustomersDemoManifest Parse(string json)
    {
        RawManifest? raw;
        try
        {
            raw = JsonSerializer.Deserialize<RawManifest>(json, SerializerOptions);
        }
        catch (JsonException)
        {
            throw Invalid("$", "The Customers manifest has invalid JSON or unsupported fields.");
        }

        if (raw?.SchemaVersion != "1")
            throw Invalid("$.schemaVersion", "Unsupported Customers manifest schema version.");
        if (raw.Customers is not { Length: > 0 })
            throw Invalid("$.customers", "At least one fictional customer is required.");

        var keys = new HashSet<(Guid TenantId, Guid Id)>();
        foreach (var (item, index) in raw.Customers.Select((item, index) => (item, index)))
        {
            var path = $"$.customers[{index}]";
            if (item is null || item.Id == Guid.Empty || item.TenantId == Guid.Empty || !keys.Add((item.TenantId, item.Id)))
                throw Invalid(path, "Customer IDs must be non-empty and unique within their tenant.");

            var validated = CustomerProfileRules.Validate(item.FullName, item.Email, item.Phone, item.AvatarColor, item.Tag);
            if (!validated.IsSuccess || validated.Value != item.Details)
                throw Invalid(path, "Use valid, canonical customer fields.");
            if (item.CreatedAtUtc == default || item.UpdatedAtUtc < item.CreatedAtUtc ||
                item.CreatedAtUtc.Offset != TimeSpan.Zero || item.UpdatedAtUtc.Offset != TimeSpan.Zero)
                throw Invalid(path, "Customer creation and update times must be ordered UTC timestamps.");
        }

        return new CustomersDemoManifest(raw.Customers.Select(item => item!).ToImmutableArray());
    }

    private static CustomersDemoManifest LoadEmbedded()
    {
        using var stream = typeof(CustomersDemoManifestCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw Invalid("$", "The required embedded Customers manifest was not found.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    private static PublishedDemoManifestValidationException Invalid(string path, string message) =>
        new([new(ResourceName, path, message)]);

    private sealed record RawManifest(string? SchemaVersion, PublishedDemoCustomer?[]? Customers);
}
