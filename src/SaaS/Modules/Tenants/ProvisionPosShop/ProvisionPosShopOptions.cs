using System.Net.Mail;

namespace SaaS.Modules.Tenants.ProvisionPosShop;

public sealed record ProvisionPosShopOptions
{
    public const string SectionName = "PosShopProvisioning";

    public string TenantSlug { get; init; } = string.Empty;
    public string TenantName { get; init; } = string.Empty;
    public string OwnerEmail { get; init; } = string.Empty;
    public string LocationName { get; init; } = string.Empty;
    public string RegisterName { get; init; } = string.Empty;
    public string PricingMode { get; init; } = string.Empty;
    public bool PricesIncludeTax => PricingMode == "inclusive";

    public bool IsValid() =>
        TenantSlug.Length is >= 1 and <= 100 &&
        IsSlugLetterOrDigit(TenantSlug[0]) && IsSlugLetterOrDigit(TenantSlug[^1]) &&
        TenantSlug.All(character => character == '-' || IsSlugLetterOrDigit(character)) &&
        IsName(TenantName, 200) && IsName(LocationName, 100) && IsName(RegisterName, 100) &&
        OwnerEmail.Length <= 256 && MailAddress.TryCreate(OwnerEmail, out var email) &&
        string.Equals(email.Address, OwnerEmail, StringComparison.Ordinal) &&
        PricingMode is "inclusive" or "exclusive";

    private static bool IsName(string value, int maximumLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength &&
        value == value.Trim() && !value.Any(char.IsControl);

    private static bool IsSlugLetterOrDigit(char character) => character is >= 'a' and <= 'z' or >= '0' and <= '9';
}
