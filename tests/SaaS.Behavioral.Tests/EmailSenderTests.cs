using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaaS.Infrastructure.Email;

namespace SaaS.Behavioral.Tests;

public sealed class EmailSenderTests
{
    [Fact]
    public void Registration_UsesSafeLoggingSenderWhenConfigurationIsAbsent()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>());

        Assert.IsType<LoggingEmailSender>(provider.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void Registration_UsesSmtpSenderWhenSmtpIsConfigured()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Email:Provider"] = "Smtp",
            ["Email:Host"] = "127.0.0.1",
            ["Email:Port"] = "1025",
            ["Email:FromAddress"] = "noreply@saas.local"
        });

        Assert.IsType<SmtpEmailSender>(provider.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public async Task LoggingSender_SkipsWithoutLoggingMessageData()
    {
        var logger = new CapturingLogger<LoggingEmailSender>();
        var sender = new LoggingEmailSender(logger);
        var message = SecretMessage();

        var result = await sender.SendAsync(message);

        Assert.Equal(EmailDeliveryStatus.Skipped, result.Status);
        AssertSafeLog(logger, message);
    }

    [Fact]
    public async Task SmtpSender_ReturnsSanitizedFailureWithoutLeakingMessageOrExceptionData()
    {
        const string exceptionSecret = "smtp-credential-secret";
        var logger = new CapturingLogger<SmtpEmailSender>();
        var sender = new SmtpEmailSender(new ThrowingTransport(exceptionSecret), logger);
        var message = SecretMessage();

        var result = await sender.SendAsync(message);

        Assert.Equal(EmailDeliveryStatus.Failed, result.Status);
        AssertSafeLog(logger, message);
        Assert.DoesNotContain(exceptionSecret, logger.Message, StringComparison.Ordinal);
        Assert.Null(logger.Exception);
    }

    [Fact]
    public async Task SmtpSender_ReportsSentAfterTransportCompletes()
    {
        var sender = new SmtpEmailSender(
            new SuccessfulTransport(),
            new CapturingLogger<SmtpEmailSender>());

        var result = await sender.SendAsync(SecretMessage());

        Assert.Equal(EmailDeliveryStatus.Sent, result.Status);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSaaSEmail(configuration);
        return services.BuildServiceProvider();
    }

    private static EmailMessage SecretMessage() => new(
        "private-recipient@example.test",
        "reset-token-subject",
        "plain reset-token-body",
        "<p>html reset-token-body</p>");

    private static void AssertSafeLog<T>(CapturingLogger<T> logger, EmailMessage message)
    {
        Assert.DoesNotContain(message.Recipient, logger.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(message.Subject, logger.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(message.PlainTextBody!, logger.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(message.HtmlBody!, logger.Message, StringComparison.Ordinal);
    }

    private sealed class SuccessfulTransport : ISmtpTransport
    {
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class ThrowingTransport(string exceptionSecret) : ISmtpTransport
    {
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(exceptionSecret);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public string Message { get; private set; } = string.Empty;
        public Exception? Exception { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Message = formatter(state, exception);
            Exception = exception;
        }
    }
}
