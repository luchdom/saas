using System.Text.Encodings.Web;

namespace SaaS.Infrastructure.Email;

public static class TransactionalEmailTemplates
{
    public static RenderedEmailTemplate RenderEmailVerification(
        EmailVerificationTemplateData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var recipientName = RequiredText(data.RecipientName, nameof(data.RecipientName));
        var verificationLink = RequiredWebLink(data.VerificationLink, nameof(data.VerificationLink));

        return RenderActionTemplate(
            "Verify your email address",
            recipientName,
            "Confirm your email address to finish setting up your account.",
            "Verify email",
            verificationLink,
            "If you did not create this account, you can ignore this message.");
    }

    public static RenderedEmailTemplate RenderPasswordReset(
        PasswordResetTemplateData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var recipientName = RequiredText(data.RecipientName, nameof(data.RecipientName));
        var resetLink = RequiredWebLink(data.ResetLink, nameof(data.ResetLink));

        return RenderActionTemplate(
            "Reset your password",
            recipientName,
            "Use the link below to choose a new password.",
            "Reset password",
            resetLink,
            "If you did not request a password reset, you can ignore this message.");
    }

    public static RenderedEmailTemplate RenderUserInvitation(
        UserInvitationTemplateData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var recipientName = RequiredText(data.RecipientName, nameof(data.RecipientName));
        var inviterName = RequiredText(data.InviterName, nameof(data.InviterName));
        var tenantName = RequiredText(data.TenantName, nameof(data.TenantName));
        var invitationLink = RequiredWebLink(data.InvitationLink, nameof(data.InvitationLink));
        var invitation = $"{inviterName} invited you to join {tenantName}.";

        return RenderActionTemplate(
            "You have been invited",
            recipientName,
            invitation,
            "Accept invitation",
            invitationLink,
            "If you were not expecting this invitation, you can ignore this message.");
    }

    public static RenderedEmailTemplate RenderWelcome(
        WelcomeEmailTemplateData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var recipientName = RequiredText(data.RecipientName, nameof(data.RecipientName));
        var encodedRecipientName = HtmlEncoder.Default.Encode(recipientName);

        return new RenderedEmailTemplate(
            "Your account is ready",
            $"Hello {recipientName},\n\nYour account is ready. You can now sign in and get started.\n\nWelcome!",
            $"""
            <!doctype html>
            <html lang="en">
            <body>
              <p>Hello {encodedRecipientName},</p>
              <p>Your account is ready. You can now sign in and get started.</p>
              <p>Welcome!</p>
            </body>
            </html>
            """);
    }

    private static RenderedEmailTemplate RenderActionTemplate(
        string subject,
        string recipientName,
        string actionDescription,
        string actionLabel,
        Uri actionLink,
        string fallback)
    {
        var absoluteLink = actionLink.AbsoluteUri;
        var encodedRecipientName = HtmlEncoder.Default.Encode(recipientName);
        var encodedActionDescription = HtmlEncoder.Default.Encode(actionDescription);
        var encodedActionLabel = HtmlEncoder.Default.Encode(actionLabel);
        var encodedLink = HtmlEncoder.Default.Encode(absoluteLink);
        var encodedFallback = HtmlEncoder.Default.Encode(fallback);

        return new RenderedEmailTemplate(
            subject,
            $"Hello {recipientName},\n\n{actionDescription}\n\n{absoluteLink}\n\n{fallback}",
            $"""
            <!doctype html>
            <html lang="en">
            <body>
              <p>Hello {encodedRecipientName},</p>
              <p>{encodedActionDescription}</p>
              <p><a href="{encodedLink}">{encodedActionLabel}</a></p>
              <p>{encodedFallback}</p>
            </body>
            </html>
            """);
    }

    private static string RequiredText(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A required template value was not supplied.", parameterName);
        }

        if (value.Any(char.IsControl))
        {
            throw new ArgumentException("Template text cannot contain control characters.", parameterName);
        }

        return value.Trim();
    }

    private static Uri RequiredWebLink(Uri? value, string parameterName)
    {
        if (value is null ||
            !value.IsAbsoluteUri ||
            (value.Scheme != Uri.UriSchemeHttps && value.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("A required absolute HTTP(S) link was not supplied.", parameterName);
        }

        return value;
    }
}
