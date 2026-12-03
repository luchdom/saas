using SaaS.Shared.Configuration.DemoData;
using SaaS.Modules.Tasks.Data.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class PublishedDemoManifestTests
{
    [Fact]
    public void Embedded_Core_Manifest_Loads_As_An_Immutable_Catalog()
    {
        var loader = new EmbeddedPublishedDemoManifestLoader();

        var manifest = loader.Load();
        var catalog = new PublishedDemoProfileCatalog(loader);

        Assert.Equal(PublishedDemoManifest.SchemaVersion, "1");
        Assert.Equal(["User", "Support", "Admin"], catalog.LoginSelectorProfiles.Select(profile => profile.PlatformRole));
        Assert.Equal([1, 2, 3], catalog.LoginSelectorProfiles.Select(profile => profile.SelectorOrder));
        Assert.Equal(3, manifest.Tenants.Count);
        Assert.Contains(manifest.Tenants, tenant => tenant.Status == "Inactive");
        Assert.Equal(2, manifest.Memberships.Count(membership => membership.UserId == "demo-user-001"));
        Assert.DoesNotContain(manifest.Memberships, membership => membership.UserId is "demo-support-001" or "demo-admin-001");
        Assert.DoesNotContain(manifest.Memberships, membership =>
            membership.Id == Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1302") ||
            membership.Id == Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1303"));
        Assert.Contains(manifest.Memberships, membership =>
            membership.Id == Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1305") &&
            membership.TenantId == Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202") &&
            membership.UserId == "demo-user-001");
        Assert.Contains(manifest.Memberships, membership =>
            membership.Id == Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1306") &&
            membership.TenantId == Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201") &&
            membership.UserId == "demo-owner-001");
        Assert.Equal("Local", Assert.Single(manifest.Subscriptions).Provider);
        Assert.False(catalog.CanAuthenticate("demo-user-001", false));
        Assert.True(catalog.CanAuthenticate("unrelated-user", false));
    }

    [Theory]
    [MemberData(nameof(InvalidManifests))]
    public void Invalid_Manifest_Is_Rejected_With_No_Partial_Catalog(string json)
    {
        var exception = Assert.Throws<PublishedDemoManifestValidationException>(
            () => EmbeddedPublishedDemoManifestLoader.Parse("test-manifest", json));

        Assert.NotEmpty(exception.Errors);
    }

    [Fact]
    public async Task Validation_Failure_Prevents_Seeder_Resolution()
    {
        var provider = new CountingServiceProvider();
        var orchestrator = new PublishedDemoSeedOrchestrator(new FailingLoader(), provider);

        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() => orchestrator.SeedAsync(CancellationToken.None));

        Assert.Equal(0, provider.RequestCount);
    }

    [Fact]
    public async Task Inactive_Profile_Status_Is_Rejected_Before_Any_Seeder_Is_Resolved()
    {
        var invalidManifest = ReadEmbeddedManifest().Replace(
            "\"status\": \"Active\", \"showInLoginSelector\": true",
            "\"status\": \"Inactive\", \"showInLoginSelector\": true",
            StringComparison.Ordinal);
        var provider = new CountingServiceProvider();
        var orchestrator = new PublishedDemoSeedOrchestrator(
            new ParsedManifestLoader(invalidManifest), provider);

        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() =>
            orchestrator.SeedAsync(CancellationToken.None));

        Assert.Equal(0, provider.RequestCount);
    }

    [Fact]
    public async Task Module_Validation_Failure_Prevents_Seeder_Resolution()
    {
        var provider = new ValidatorServiceProvider(new FailingValidator());
        var orchestrator = new PublishedDemoSeedOrchestrator(new EmbeddedPublishedDemoManifestLoader(), provider);

        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() => orchestrator.SeedAsync(CancellationToken.None));

        Assert.DoesNotContain(typeof(IEnumerable<IPublishedDemoManifestSeeder>), provider.RequestedTypes);
    }

    [Theory]
    [MemberData(nameof(InvalidTasksManifests))]
    public void Invalid_Tasks_Manifest_Is_Rejected(string json)
    {
        Assert.Throws<PublishedDemoManifestValidationException>(
            () => TasksDemoManifestCatalog.Parse("tasks-test-manifest", json));
    }

    public static IEnumerable<object[]> InvalidManifests()
    {
        var valid = ReadEmbeddedManifest();
        yield return [valid.Replace("\"schemaVersion\": \"1\"", "\"schemaVersion\": \"2\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"showInLoginSelector\"", "\"ShowInLoginSelector\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"demo-support-001\"", "\"demo-user-001\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"example-retail\"", "\"starter-demo\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"4f6ec8df-c4f4-4577-9fb5-4cbbfcb03203\"", "\"not-a-guid\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"tenantId\": \"4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201\", \"userId\": \"demo-user-001\"", "\"tenantId\": \"4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201\", \"userId\": \"missing-user-001\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"provider\": \"Local\"", "\"provider\": \"Remote\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"status\": \"Active\", \"currentPeriodStartUtc\"", "\"status\": \"Unknown\", \"currentPeriodStartUtc\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"status\": \"Active\", \"showInLoginSelector\": true", "\"status\": \"Inactive\", \"showInLoginSelector\": true", StringComparison.Ordinal)];
        yield return [valid.Replace("\"externalCustomerId\": null", "\"externalCustomerId\": \"cus_123\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"2026-04-04T00:00:00Z\"", "\"2026-04-04\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"schemaVersion\": \"1\",", "\"schemaVersion\": \"1\", \"password\": \"not-a-secret\",", StringComparison.Ordinal)];
        yield return [valid.Replace("\"schemaVersion\": \"1\",", "\"schemaVersion\": \"1\", \"schemaVersion\": \"1\",", StringComparison.Ordinal)];
    }

    public static IEnumerable<object[]> InvalidTasksManifests()
    {
        var valid = ReadEmbeddedTasksManifest();
        yield return [valid.Replace("\"schemaVersion\": \"1\"", "\"schemaVersion\": \"2\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"status\": \"Todo\"", "\"status\": \"Future\"", StringComparison.Ordinal)];
        yield return [valid.Replace("\"title\":", "\"password\": \"not-a-secret\", \"title\":", StringComparison.Ordinal)];
        yield return [valid.Replace("\"createdAtUtc\":", "\"unexpected\": true, \"createdAtUtc\":", StringComparison.Ordinal)];
        yield return [valid.Replace("8b6f0f03-c2c3-48be-a279-6a9ad6e5f001", "not-a-guid", StringComparison.Ordinal)];
    }

    private static string ReadEmbeddedManifest()
    {
        var resource = PublishedDemoManifestResourceRegistry.Core.Single().Name;
        using var stream = typeof(Program).Assembly.GetManifestResourceStream(resource);
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private static string ReadEmbeddedTasksManifest()
    {
        using var stream = typeof(Program).Assembly.GetManifestResourceStream(TasksDemoManifestCatalog.ResourceName);
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private sealed class FailingLoader : IPublishedDemoManifestLoader
    {
        public PublishedDemoManifest Load() => throw new PublishedDemoManifestValidationException(
            [new("test-manifest", "$", "invalid")]);
    }

    private sealed class ParsedManifestLoader(string json) : IPublishedDemoManifestLoader
    {
        public PublishedDemoManifest Load() => EmbeddedPublishedDemoManifestLoader.Parse("test-manifest", json);
    }

    private sealed class CountingServiceProvider : IServiceProvider
    {
        public int RequestCount { get; private set; }
        public object? GetService(Type serviceType)
        {
            RequestCount++;
            return null;
        }
    }

    private sealed class FailingValidator : IPublishedDemoManifestValidator
    {
        public Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken) =>
            throw new PublishedDemoManifestValidationException([new("tasks-manifest", "$", "invalid")]);
    }

    private sealed class ValidatorServiceProvider(IPublishedDemoManifestValidator validator) : IServiceProvider
    {
        public List<Type> RequestedTypes { get; } = [];

        public object? GetService(Type serviceType)
        {
            RequestedTypes.Add(serviceType);
            return serviceType == typeof(IEnumerable<IPublishedDemoManifestValidator>)
                ? new[] { validator }
                : null;
        }
    }
}
