using SaaS.Shared.Observability;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SaaS.Shared.Exceptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using SaaS.Testing;

namespace SaaS.Behavioral.Tests;

public sealed class ObservabilityTests
{
    [Theory]
    [InlineData("request-123")]
    [InlineData("request_123.abc")]
    public void Normalize_AcceptsSafeCorrelationIds(string value)
    {
        Assert.Equal(value, CorrelationIdMiddleware.Normalize(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("contains a space")]
    [InlineData("contains/slash")]
    public void Normalize_RejectsUnsafeCorrelationIds(string value)
    {
        Assert.Null(CorrelationIdMiddleware.Normalize(value));
    }

    [Fact]
    public void Normalize_RejectsOverlongCorrelationIds()
    {
        Assert.Null(CorrelationIdMiddleware.Normalize(new string('a', CorrelationIdMiddleware.MaximumLength + 1)));
    }

    [Fact]
    public void TryCreateLogsEndpoint_RequiresHttpsAndUsesLogsPath()
    {
        Assert.True(ObservabilityExtensions.TryCreateLogsEndpoint("https://example.test", out var endpoint));
        Assert.Equal("https://example.test/i/v1/logs", endpoint.AbsoluteUri);
        Assert.False(ObservabilityExtensions.TryCreateLogsEndpoint("http://example.test", out _));
        Assert.True(ObservabilityExtensions.TryCreateLogsEndpoint("http://127.0.0.1:4318", out _, true));
        Assert.False(ObservabilityExtensions.TryCreateLogsEndpoint("http://example.test", out _, true));
        Assert.False(ObservabilityExtensions.TryCreateLogsEndpoint(null, out _));
    }

    [Fact]
    public void ResolveLogsEndpoint_DisablesOnlyWhenBothSettingsAreAbsent()
    {
        Assert.Null(ObservabilityExtensions.ResolveLogsEndpoint(null, null));
        Assert.Throws<InvalidOperationException>(() => ObservabilityExtensions.ResolveLogsEndpoint("token", null));
        Assert.Throws<InvalidOperationException>(() => ObservabilityExtensions.ResolveLogsEndpoint(null, "https://example.test"));
        Assert.Throws<InvalidOperationException>(() => ObservabilityExtensions.ResolveLogsEndpoint("token", "http://example.test"));
        Assert.NotNull(ObservabilityExtensions.ResolveLogsEndpoint("token", "https://example.test"));
    }

    [Theory]
    [InlineData("SaaS.Shared.Observability.RequestLoggingMiddleware", true)]
    [InlineData("SaaS.Shared.Exceptions.GlobalExceptionHandler", true)]
    [InlineData("Microsoft.EntityFrameworkCore.Database.Command", false)]
    [InlineData("SaaS.Modules.Example.FutureHandler", false)]
    public void ExportCategoryAllowlist_IsClosedByDefault(string category, bool expected)
    {
        Assert.Equal(expected, ObservabilityExtensions.IsSafeExportCategory(category));
    }

    [Theory]
    [InlineData("request-123", "request-123")]
    [InlineData("unsafe value", null)]
    public async Task CorrelationMiddleware_ReturnsAcceptedOrReplacementId(string incoming, string? expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = incoming;
        var middleware = new CorrelationIdMiddleware(
            _ => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        var actual = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.False(string.IsNullOrWhiteSpace(actual));
        if (expected is not null)
        {
            Assert.Equal(expected, actual);
        }
        else
        {
            Assert.NotEqual(incoming, actual);
        }
    }

    [Fact]
    public async Task GlobalExceptionHandler_DoesNotLogOrReturnExceptionContent()
    {
        const string secret = "secret-value-that-must-not-egress";
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var handler = new GlobalExceptionHandler(logger);
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/controlled-failure";
        context.Response.Body = new MemoryStream();

        await handler.TryHandleAsync(context, new InvalidOperationException(secret), CancellationToken.None);
        context.Response.Body.Position = 0;
        var response = await new StreamReader(context.Response.Body).ReadToEndAsync();

        Assert.Null(logger.Exception);
        Assert.DoesNotContain(secret, logger.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, response, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), logger.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HttpPipeline_LogsHandled500AndKeepsResponseAndLogSecretSafe()
    {
        const string secret = "pipeline-secret-that-must-not-egress";
        var logProvider = new ScopeCapturingLoggerProvider();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logProvider);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddObservabilityTestAccessors();

        await using var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseExceptionHandler();
        app.MapGet("/controlled-failure", (HttpContext _) =>
            Task.FromException(new InvalidOperationException(secret)));
        await app.StartAsync();

        var response = await app.GetTestClient().GetAsync("/controlled-failure");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(StatusCodes.Status500InternalServerError, (int)response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single()));
        var requestLog = logProvider.Records.Single(record =>
            record.Category == typeof(RequestLoggingMiddleware).FullName);
        var exceptionLog = logProvider.Records.Single(record =>
            record.Category == typeof(GlobalExceptionHandler).FullName);
        Assert.Contains("responded 500", requestLog.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, requestLog.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, exceptionLog.Message, StringComparison.Ordinal);
        Assert.Null(exceptionLog.Exception);
        Assert.False(string.IsNullOrWhiteSpace(requestLog.Scopes["CorrelationId"]?.ToString()));
        Assert.False(string.IsNullOrWhiteSpace(requestLog.Scopes["TraceId"]?.ToString()));
        Assert.False(string.IsNullOrWhiteSpace(requestLog.Scopes["SpanId"]?.ToString()));
        Assert.Equal(requestLog.Scopes["CorrelationId"], exceptionLog.Scopes["CorrelationId"]);
        Assert.DoesNotContain(secret, body, StringComparison.Ordinal);
    }

    [Fact]
    public void RequestLogging_ExcludesHealthNoiseAndPseudonymizesUsers()
    {
        Assert.True(RequestLoggingMiddleware.IsHealthPath("/health/ready"));
        Assert.False(RequestLoggingMiddleware.IsHealthPath("/api/tasks"));
        Assert.Equal(RequestLoggingMiddleware.Pseudonymize("user-123"), RequestLoggingMiddleware.Pseudonymize("user-123"));
        Assert.NotEqual("user-123", RequestLoggingMiddleware.Pseudonymize("user-123"));
        Assert.Null(RequestLoggingMiddleware.Pseudonymize(null));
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

    private sealed class ScopeCapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider? _scopeProvider;

        public ConcurrentQueue<CapturedLog> Records { get; } = new();

        public ILogger CreateLogger(string categoryName) => new ScopeCapturingLogger(this, categoryName);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class ScopeCapturingLogger(
            ScopeCapturingLoggerProvider provider,
            string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var scopes = new Dictionary<string, object?>();
                provider._scopeProvider?.ForEachScope((scope, values) =>
                {
                    if (scope is IEnumerable<KeyValuePair<string, object?>> properties)
                    {
                        foreach (var property in properties)
                        {
                            values[property.Key] = property.Value;
                        }
                    }
                }, scopes);

                provider.Records.Enqueue(new CapturedLog(
                    category,
                    formatter(state, exception),
                    exception,
                    scopes));
            }
        }
    }

    private sealed record CapturedLog(
        string Category,
        string Message,
        Exception? Exception,
        IReadOnlyDictionary<string, object?> Scopes);
}
