namespace SaaS.Modules.Staff.Data.DemoData;

public sealed record PublishedDemoStaff(
    Guid TenantId, Guid Id, string FullName, string? Email, string? Phone,
    string AvatarColor, string? Title, DateTime CreatedAtUtc);
