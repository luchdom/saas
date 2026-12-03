using SaaS.Infrastructure.Email;

var outputDirectory = Path.GetFullPath(
    args.Length == 0
        ? Path.Combine(Directory.GetCurrentDirectory(), ".artifacts", "email-previews")
        : args[0]);
Directory.CreateDirectory(outputDirectory);

var samples = new Dictionary<string, RenderedEmailTemplate>
{
    ["verification"] = TransactionalEmailTemplates.RenderEmailVerification(
        new EmailVerificationTemplateData(
            "Alex & Co",
            new Uri("https://app.example.test/verify?token=sample-verification"))),
    ["password-reset"] = TransactionalEmailTemplates.RenderPasswordReset(
        new PasswordResetTemplateData(
            "Taylor",
            new Uri("https://app.example.test/reset?token=sample-reset"))),
    ["invitation"] = TransactionalEmailTemplates.RenderUserInvitation(
        new UserInvitationTemplateData(
            "Jordan",
            "Morgan",
            "Northwind",
            new Uri("https://app.example.test/invitations/accept?token=sample-invite"))),
    ["welcome"] = TransactionalEmailTemplates.RenderWelcome(
        new WelcomeEmailTemplateData("Casey"))
};

foreach (var (name, rendered) in samples)
{
    File.WriteAllText(Path.Combine(outputDirectory, $"{name}.html"), rendered.HtmlBody);
    File.WriteAllText(
        Path.Combine(outputDirectory, $"{name}.txt"),
        $"Subject: {rendered.Subject}{Environment.NewLine}{Environment.NewLine}{rendered.PlainTextBody}");
}

Console.WriteLine($"Wrote {samples.Count} transactional email previews to {outputDirectory}");
