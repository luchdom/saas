namespace SaaS.Infrastructure.Authentication;

public static class OpenIddictScopeNames
{
    public const string Profile = "profile";
    public const string Tasks = "tasks";
    public const string Tenant = "tenant";

    public static readonly string[] All =
    [
        Profile,
        Tasks,
        Tenant
    ];
}
