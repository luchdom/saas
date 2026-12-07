namespace SaaS.Modules.Customers;

public abstract record CustomerDetailsRequest
{
    public string? FullName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? AvatarColor { get; init; }
    public string? Tag { get; init; }

    public override string ToString() => GetType().ToString();
}
