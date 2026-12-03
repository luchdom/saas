namespace SaaS.Modules.Tenants.GetTenant;

public sealed record GetTenantRequest
{
    public string Slug { get; set; } = string.Empty;

    public override string ToString() => GetType().ToString();
}
