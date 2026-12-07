namespace SaaS.Modules.Customers;

internal sealed record CustomerDetails(string FullName, string? Email, string? Phone, string AvatarColor, string Tag)
{
    public override string ToString() => GetType().ToString();
}
