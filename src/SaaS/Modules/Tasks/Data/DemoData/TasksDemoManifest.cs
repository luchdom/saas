using System.Collections.Immutable;

namespace SaaS.Modules.Tasks.Data.DemoData;

public sealed class TasksDemoManifest(IEnumerable<PublishedDemoTask> tasks)
{
    public const string SchemaVersion = "1";

    public IReadOnlyList<PublishedDemoTask> Tasks { get; } = tasks.ToImmutableArray();
}
