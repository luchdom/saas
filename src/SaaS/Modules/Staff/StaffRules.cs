using System.Net.Mail;
using Ardalis.Result;

namespace SaaS.Modules.Staff;

internal static class StaffRules
{
    public const int NameMaxLength = 160;
    public const int TitleMaxLength = 160;
    public const int EmailMaxLength = 254;
    public const int PhoneMaxLength = 64;
    public const int SearchMaxLength = 160;
    public const int MaximumPage = 10_000;
    public const int MaximumPageSize = 48;
    public const string DefaultAvatarColor = "#db2777";

    private static readonly HashSet<string> Palette =
        [DefaultAvatarColor, "#2563eb", "#7c3aed", "#16a34a", "#d97706", "#0891b2", "#e11d48", "#4f46e5"];

    public static StaffDetails Normalize(StaffDetails details) => new(
        Optional(details.FullName), Optional(details.Email), Optional(details.Phone),
        Optional(details.AvatarColor)?.ToLowerInvariant() ?? DefaultAvatarColor, Optional(details.Title));

    public static IReadOnlyList<ValidationError> Validate(StaffDetails details)
    {
        var errors = new List<ValidationError>();
        if (details.FullName is null || details.FullName.Length > NameMaxLength || details.FullName.Any(char.IsControl))
            errors.Add(Invalid("fullName", $"Enter a full name of up to {NameMaxLength} characters."));
        if (details.Title is { } title && (title.Length > TitleMaxLength || title.Any(char.IsControl)))
            errors.Add(Invalid("title", $"Enter a title of up to {TitleMaxLength} characters."));
        if (details.Email is { } email && (email.Length > EmailMaxLength || email.Any(char.IsControl) ||
            !MailAddress.TryCreate(email, out var address) || !string.Equals(address.Address, email, StringComparison.Ordinal)))
            errors.Add(Invalid("email", "Enter a valid email address."));
        if (details.Phone is { } phone && (phone.Length > PhoneMaxLength || phone.Count(char.IsAsciiDigit) < 3 ||
            phone.Any(character => !char.IsAsciiDigit(character) && character is not (' ' or '+' or '-' or '(' or ')' or '.'))))
            errors.Add(Invalid("phone", "Enter a phone number using digits or standard phone punctuation."));
        if (details.AvatarColor is null || !Palette.Contains(details.AvatarColor))
            errors.Add(Invalid("avatarColor", "Choose one of the available avatar colors."));
        return errors;
    }

    public static IReadOnlyList<ValidationError> ValidateList(string? search, int page, int pageSize)
    {
        var errors = new List<ValidationError>();
        if (search is { Length: > SearchMaxLength })
            errors.Add(Invalid("search", $"Search must be at most {SearchMaxLength} characters."));
        else if (search?.Any(char.IsControl) is true)
            errors.Add(Invalid("search", "Search must contain text characters only."));
        if (page is < 1 or > MaximumPage)
            errors.Add(Invalid("page", $"Page must be between 1 and {MaximumPage}."));
        if (pageSize is < 1 or > MaximumPageSize)
            errors.Add(Invalid("pageSize", $"Page size must be between 1 and {MaximumPageSize}."));
        return errors;
    }

    public static ValidationError Invalid(string identifier, string message) =>
        new() { Identifier = identifier, ErrorMessage = message };

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
