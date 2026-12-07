namespace SaaS.Modules.Customers.Data.Entities;

public sealed class CustomerEntity
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PhoneDigits { get; set; }
    public string AvatarColor { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public long Version { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset? ArchivedAtUtc { get; set; }
}
