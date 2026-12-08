namespace SaaS.Modules.Customers;

public sealed record CustomerPickerEntry(Guid Id, string FullName, string? Email, string AvatarColor, string Tag)
{
    public override string ToString() => GetType().ToString();
}
