namespace SaaS.Modules.Memberships.ListMemberships;

public sealed record ListMembershipsRequest
{
    public Guid TenantId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public string? Search { get; init; }
    public string? Status { get; init; }
}
