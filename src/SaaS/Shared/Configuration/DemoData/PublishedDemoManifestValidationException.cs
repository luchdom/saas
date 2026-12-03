using System.Collections.Immutable;

namespace SaaS.Shared.Configuration.DemoData;

public sealed class PublishedDemoManifestValidationException : InvalidOperationException
{
    public PublishedDemoManifestValidationException(IEnumerable<PublishedDemoManifestValidationError> errors)
        : base("The published demo manifest is invalid. " + string.Join(" ", errors.Select(error => $"[{error.ResourceName}:{error.Path}] {error.Message}")))
    {
        Errors = errors.ToImmutableArray();
    }

    public IReadOnlyList<PublishedDemoManifestValidationError> Errors { get; }
}
