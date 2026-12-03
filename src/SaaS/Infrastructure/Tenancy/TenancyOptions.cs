using SaaS.Shared.Constants;

namespace SaaS.Infrastructure.Tenancy;

public sealed class TenancyOptions
{
    public const string SectionName = "Tenancy";

    public string HeaderName { get; set; } = HeaderNames.TenantId;
}
