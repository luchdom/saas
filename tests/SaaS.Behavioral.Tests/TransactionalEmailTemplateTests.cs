using SaaS.Infrastructure.Email;

namespace SaaS.Behavioral.Tests;

public sealed class TransactionalEmailTemplateTests
{
    [Fact]
    public void Verification_RendersDeterministicMultipartContent()
    {
        var link = new Uri("https://app.example.test/verify?token=verification-token");

        var rendered = TransactionalEmailTemplates.RenderEmailVerification(
            new EmailVerificationTemplateData("Alex", link));

        Assert.Equal("Verify your email address", rendered.Subject);
        Assert.Contains("Hello Alex", rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains(link.AbsoluteUri, rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("Verify email", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(link.AbsoluteUri, rendered.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void PasswordReset_RendersDeterministicMultipartContent()
    {
        var link = new Uri("https://app.example.test/reset?token=reset-token");

        var rendered = TransactionalEmailTemplates.RenderPasswordReset(
            new PasswordResetTemplateData("Taylor", link));

        Assert.Equal("Reset your password", rendered.Subject);
        Assert.Contains("choose a new password", rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains(link.AbsoluteUri, rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("Reset password", rendered.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Invitation_RendersAllTypedValues()
    {
        var link = new Uri("https://app.example.test/invitations/accept?token=invite-token");

        var rendered = TransactionalEmailTemplates.RenderUserInvitation(
            new UserInvitationTemplateData("Jordan", "Morgan", "Northwind", link));

        Assert.Equal("You have been invited", rendered.Subject);
        Assert.Contains("Morgan invited you to join Northwind", rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains(link.AbsoluteUri, rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("Accept invitation", rendered.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Welcome_RendersAccountReadyContent()
    {
        var rendered = TransactionalEmailTemplates.RenderWelcome(
            new WelcomeEmailTemplateData("Casey"));

        Assert.Equal("Your account is ready", rendered.Subject);
        Assert.Contains("Hello Casey", rendered.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("sign in and get started", rendered.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void HtmlOutput_EncodesNamesAndLinkAttributes()
    {
        var link = new Uri("https://app.example.test/invitations/accept?tenant=A%26B&token=%3Csecret%3E");

        var rendered = TransactionalEmailTemplates.RenderUserInvitation(
            new UserInvitationTemplateData("<Jordan>", "Morgan & Co", "A < B", link));

        Assert.DoesNotContain("<Jordan>", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Morgan & Co", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("A < B", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;Jordan&gt;", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Morgan &amp; Co", rendered.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("tenant=A%26B&amp;token=%3Csecret%3E", rendered.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void RequiredVariables_AreValidatedBeforeRendering()
    {
        var link = new Uri("https://app.example.test/action");
        var relativeLink = new Uri("/relative", UriKind.Relative);

        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderEmailVerification(
                new EmailVerificationTemplateData(" ", link)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderEmailVerification(
                new EmailVerificationTemplateData("Alex", null!)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderPasswordReset(
                new PasswordResetTemplateData(" ", link)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderPasswordReset(
                new PasswordResetTemplateData("Taylor", relativeLink)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderUserInvitation(
                new UserInvitationTemplateData(" ", "Morgan", "Northwind", link)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderUserInvitation(
                new UserInvitationTemplateData("Jordan", "Morgan\nAdmin", "Northwind", link)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderUserInvitation(
                new UserInvitationTemplateData("Jordan", "Morgan", " ", link)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderUserInvitation(
                new UserInvitationTemplateData("Jordan", "Morgan", "Northwind", relativeLink)));
        Assert.Throws<ArgumentException>(() =>
            TransactionalEmailTemplates.RenderWelcome(
                new WelcomeEmailTemplateData(" ")));
    }

    [Fact]
    public void RenderedContent_CreatesExistingProviderNeutralMessage()
    {
        var rendered = TransactionalEmailTemplates.RenderWelcome(
            new WelcomeEmailTemplateData("Casey"));

        var message = rendered.CreateMessage("casey@example.test");

        Assert.Equal("casey@example.test", message.Recipient);
        Assert.Equal(rendered.Subject, message.Subject);
        Assert.Equal(rendered.PlainTextBody, message.PlainTextBody);
        Assert.Equal(rendered.HtmlBody, message.HtmlBody);
    }
}
