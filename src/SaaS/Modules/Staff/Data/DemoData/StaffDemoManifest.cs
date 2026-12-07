namespace SaaS.Modules.Staff.Data.DemoData;

public sealed record StaffDemoManifest(string? SchemaVersion, IReadOnlyList<PublishedDemoStaff>? Items);
