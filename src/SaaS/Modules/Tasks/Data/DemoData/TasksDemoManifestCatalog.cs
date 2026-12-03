using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Tasks.Data.DemoData;

public interface ITasksDemoManifestCatalog
{
    TasksDemoManifest Load();
}

/// <summary>Loads only the Tasks module's compile-time-known embedded demo manifest.</summary>
public sealed class TasksDemoManifestCatalog : ITasksDemoManifestCatalog
{
    internal const string ResourceName = "SaaS.Modules.Tasks.Data.DemoData.Manifests.tasks.v1.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly Lazy<TasksDemoManifest> manifest;

    public TasksDemoManifestCatalog()
        : this(typeof(TasksDemoManifestCatalog).Assembly)
    {
    }

    internal TasksDemoManifestCatalog(Assembly assembly) =>
        manifest = new Lazy<TasksDemoManifest>(() => LoadEmbedded(assembly), LazyThreadSafetyMode.ExecutionAndPublication);

    public TasksDemoManifest Load() => manifest.Value;

    internal static TasksDemoManifest Parse(string resourceName, string json)
    {
        var errors = new List<PublishedDemoManifestValidationError>();
        RawTasksManifest? raw = null;

        try
        {
            using var document = JsonDocument.Parse(json);
            FindUnsafeJson(document.RootElement, "$", resourceName, errors);
            raw = JsonSerializer.Deserialize<RawTasksManifest>(json, SerializerOptions);
            if (raw is null)
            {
                errors.Add(new(resourceName, "$", "The Tasks manifest must be a JSON object."));
            }
        }
        catch (JsonException exception)
        {
            errors.Add(new(resourceName, "$", $"Invalid JSON: {exception.Message}"));
        }

        if (raw is not null)
        {
            Validate(raw, resourceName, errors);
        }

        if (errors.Count > 0)
        {
            throw new PublishedDemoManifestValidationException(errors);
        }

        return new TasksDemoManifest(raw!.Tasks!.Select(task => new PublishedDemoTask(
            ParseGuid(task.Id!, resourceName),
            ParseGuid(task.TenantId!, resourceName),
            task.Title!,
            task.Description,
            task.Status!,
            ParseUtcDate(task.CreatedAtUtc!, resourceName),
            ParseUtcDate(task.UpdatedAtUtc!, resourceName))));
    }

    private static TasksDemoManifest LoadEmbedded(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            throw new PublishedDemoManifestValidationException(
                [new(ResourceName, "$", "The required embedded Tasks manifest was not found.")]);
        }

        using var reader = new StreamReader(stream);
        return Parse(ResourceName, reader.ReadToEnd());
    }

    private static void Validate(RawTasksManifest raw, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        Require(string.Equals(raw.SchemaVersion, TasksDemoManifest.SchemaVersion, StringComparison.Ordinal), "$.schemaVersion", "Unsupported Tasks manifest schema version.", resourceName, errors);
        Require(raw.Tasks is { Count: > 0 }, "$.tasks", "At least one task is required.", resourceName, errors);
        if (raw.Tasks is null)
        {
            return;
        }

        for (var index = 0; index < raw.Tasks.Count; index++)
        {
            var task = raw.Tasks[index];
            var path = $"$.tasks[{index}]";
            ValidateGuid(task.Id, $"{path}.id", resourceName, errors);
            ValidateGuid(task.TenantId, $"{path}.tenantId", resourceName, errors);
            ValidateText(task.Title, $"{path}.title", 200, resourceName, errors);
            if (task.Description is not null && task.Description.Length > 1000)
            {
                errors.Add(new(resourceName, $"{path}.description", "Description must not exceed 1000 characters."));
            }
            Require(IsOneOf(task.Status, "Todo", "InProgress", "Done"), $"{path}.status", "Unsupported task status.", resourceName, errors);
            ValidateUtcDate(task.CreatedAtUtc, $"{path}.createdAtUtc", resourceName, errors);
            ValidateUtcDate(task.UpdatedAtUtc, $"{path}.updatedAtUtc", resourceName, errors);
            if (TryUtcDate(task.CreatedAtUtc, out var created) && TryUtcDate(task.UpdatedAtUtc, out var updated) && updated < created)
            {
                errors.Add(new(resourceName, $"{path}.updatedAtUtc", "updatedAtUtc must not be before createdAtUtc."));
            }
        }

        ValidateDuplicates(raw.Tasks, task => task.Id, "id", resourceName, errors);
    }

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

    private static void ValidateDuplicates<T>(IEnumerable<T> items, Func<T, string?> key, string name, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        foreach (var duplicate in items.GroupBy(key, StringComparer.Ordinal).Where(group => !string.IsNullOrWhiteSpace(group.Key) && group.Count() > 1))
        {
            errors.Add(new(resourceName, "$.tasks", $"Duplicate {name} is not allowed."));
        }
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

    private static void ValidateText(string? value, string path, int maximumLength, string resourceName, List<PublishedDemoManifestValidationError> errors) =>
        Require(!string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength, path, $"A non-empty value no longer than {maximumLength} characters is required.", resourceName, errors);

    private static bool IsOneOf(string? value, params string[] allowed) => value is not null && allowed.Contains(value, StringComparer.Ordinal);

    private static void Require(bool condition, string path, string message, string resourceName, List<PublishedDemoManifestValidationError> errors)
    {
        if (!condition) errors.Add(new(resourceName, path, message));
    }

    private sealed class RawTasksManifest
    {
        public string? SchemaVersion { get; init; }
        public List<RawTask>? Tasks { get; init; }
    }

    private sealed class RawTask
    {
        public string? Id { get; init; }
        public string? TenantId { get; init; }
        public string? Title { get; init; }
        public string? Description { get; init; }
        public string? Status { get; init; }
        public string? CreatedAtUtc { get; init; }
        public string? UpdatedAtUtc { get; init; }
    }
}
