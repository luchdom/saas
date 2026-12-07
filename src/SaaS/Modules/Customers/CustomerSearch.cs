using Ardalis.Result;

namespace SaaS.Modules.Customers;

internal sealed record CustomerSearch(string Text, int Page, int PageSize)
{
    internal static Result<CustomerSearch> Validate(string? search, int page, int pageSize)
    {
        if (page is < 1 or > 10_000)
            return Result<CustomerSearch>.Invalid(CustomerProfileRules.Invalid("page", "Page must be between 1 and 10000."));
        if (pageSize is < 1 or > 48)
            return Result<CustomerSearch>.Invalid(CustomerProfileRules.Invalid("pageSize", "Page size must be between 1 and 48."));
        if (search is { Length: > 160 } || search?.Any(char.IsControl) == true)
            return Result<CustomerSearch>.Invalid(CustomerProfileRules.Invalid("search", "Enter up to 160 characters of search text."));
        return Result<CustomerSearch>.Success(new(search?.Trim() ?? string.Empty, page, pageSize));
    }

    public override string ToString() => GetType().ToString();
}
