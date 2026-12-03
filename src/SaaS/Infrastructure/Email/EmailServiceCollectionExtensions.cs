using Microsoft.Extensions.Options;

namespace SaaS.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddSaaSEmail(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(
                EmailOptions.IsValid,
                "Email configuration must be Disabled or contain a valid SMTP host, port, sender, and credential pair.")
            .ValidateOnStart();

        services.AddSingleton<LoggingEmailSender>();
        services.AddSingleton<ISmtpTransport, SmtpTransport>();
        services.AddSingleton(provider => new SmtpEmailSender(
            provider.GetRequiredService<ISmtpTransport>(),
            provider.GetRequiredService<ILogger<SmtpEmailSender>>()));
        services.AddSingleton<IEmailSender>(provider =>
            provider.GetRequiredService<IOptions<EmailOptions>>().Value.Provider switch
            {
                EmailProvider.Disabled => provider.GetRequiredService<LoggingEmailSender>(),
                EmailProvider.Smtp => provider.GetRequiredService<SmtpEmailSender>(),
                _ => throw new InvalidOperationException("Unsupported email provider configuration.")
            });

        return services;
    }
}
