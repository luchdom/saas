namespace SaaS.Modules.Customers;

public abstract record CustomerSearchRequest
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 24;

    public override string ToString() => GetType().ToString();
}
