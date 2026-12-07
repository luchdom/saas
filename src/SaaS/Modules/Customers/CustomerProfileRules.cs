using System.Net.Mail;
using Ardalis.Result;

namespace SaaS.Modules.Customers;

internal static class CustomerProfileRules
{
    internal const int FullNameLimit = 160;
    internal const int EmailLimit = 254;
    internal const int PhoneLimit = 64;

    internal static Result<CustomerDetails> Validate(string? name, string? email, string? phone, string? avatarColor, string? tag)
    {
        var fullName = TrimOptional(name);
        email = TrimOptional(email);
        phone = TrimOptional(phone);
        avatarColor = TrimOptional(avatarColor)?.ToLowerInvariant() ?? "#db2777";
        tag = TrimOptional(tag) ?? "New";

        var errors = new List<ValidationError>();
        if (fullName is null || !IsBoundedText(fullName, FullNameLimit))
            errors.Add(Invalid("fullName", "Enter a full name of up to 160 characters."));
        if (email is not null && (!IsBoundedText(email, EmailLimit) || !MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.Ordinal)))
            errors.Add(Invalid("email", "Enter a valid email address."));
        if (phone is not null && (!IsBoundedText(phone, PhoneLimit) || !phone.Any(char.IsAsciiDigit)))
            errors.Add(Invalid("phone", "Enter a phone number of up to 64 characters."));
        if (avatarColor is not ("#db2777" or "#2563eb" or "#7c3aed" or "#16a34a" or "#d97706" or "#0891b2" or "#e11d48" or "#4f46e5"))
            errors.Add(Invalid("avatarColor", "Choose a color from the palette."));
        if (tag is not ("New" or "Regular" or "Member" or "VIP"))
            errors.Add(Invalid("tag", "Choose New, Regular, Member or VIP."));

        return errors.Count == 0
            ? Result<CustomerDetails>.Success(new(fullName!, email, phone, avatarColor, tag))
            : Result<CustomerDetails>.Invalid(errors);
    }

    internal static string? PhoneDigits(string? phone) =>
        phone is null ? null : new(phone.Where(char.IsAsciiDigit).ToArray());

    internal static ValidationError Invalid(string field, string message) => new() { Identifier = field, ErrorMessage = message };

    private static bool IsBoundedText(string value, int limit) => value.Length <= limit && !value.Any(char.IsControl);

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
