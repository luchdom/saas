using System.ComponentModel.DataAnnotations;

namespace SaaS.Shared.Configuration;

public sealed class ApplicationOptions
{
    public const string SectionName = "Application";

    [Required]
    public bool ApplyMigrationsOnStartup { get; init; }

    [Required]
    public bool SeedReferenceData { get; init; }
}
