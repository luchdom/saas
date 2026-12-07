namespace SaaS.Modules.Customers.Data.DemoData;

public sealed record PublishedDemoCustomer(Guid TenantId, Guid Id, string FullName, string? Email, string? Phone,
    string AvatarColor, string Tag, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc)
{
    internal CustomerDetails Details => new(FullName, Email, Phone, AvatarColor, Tag);
    public override string ToString() => GetType().ToString();
}
