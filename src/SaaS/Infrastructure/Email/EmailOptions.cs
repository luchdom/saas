using System.Net.Mail;

namespace SaaS.Infrastructure.Email;

public enum EmailProvider
{
    Disabled,
    Smtp
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public EmailProvider Provider { get; init; } = EmailProvider.Disabled;
    public string? Host { get; init; }
    public int Port { get; init; } = 1025;
    public bool UseTls { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string? FromAddress { get; init; }
    public string? FromName { get; init; }

    internal static bool IsValid(EmailOptions options)
    {
        if (options.Provider == EmailProvider.Disabled)
        {
            return true;
        }

        var hasValidSender = MailAddress.TryCreate(options.FromAddress, out _);
        var hasCredentialPair = string.IsNullOrWhiteSpace(options.Username)
            == string.IsNullOrWhiteSpace(options.Password);

        return options.Provider == EmailProvider.Smtp
            && !string.IsNullOrWhiteSpace(options.Host)
            && options.Port is > 0 and <= 65535
            && hasValidSender
            && hasCredentialPair;
    }
}
