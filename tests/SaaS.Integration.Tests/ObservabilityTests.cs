using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaaS.Shared.Observability;
using SaaS.Testing;

namespace SaaS.Integration.Tests;

public sealed class ObservabilityTests
{
    [Fact]
    public async Task OtlpExporter_SendsExpectedSafePayloadToDevelopmentLoopbackReceiver()
    {
        const string fakeToken = "fake-project-token";
        var received = new TaskCompletionSource<CapturedOtlpRequest>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var receiverBuilder = WebApplication.CreateBuilder();
        receiverBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        receiverBuilder.Logging.ClearProviders();
        await using var receiver = receiverBuilder.Build();
        receiver.MapPost("/i/v1/logs", async context =>
        {
            await using var payload = new MemoryStream();
            await context.Request.Body.CopyToAsync(payload);
            received.TrySetResult(new CapturedOtlpRequest(
                context.Request.Path,
                context.Request.Headers.Authorization.ToString(),
                context.Request.ContentType,
                payload.ToArray()));
            context.Response.StatusCode = StatusCodes.Status200OK;
        });
        await receiver.StartAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["POSTHOG_PROJECT_TOKEN"] = fakeToken,
            ["POSTHOG_HOST"] = receiver.Urls.Single(),
            ["POSTHOG_ENVIRONMENT"] = "contract-test"
        });
        builder.Services.AddSaaSObservability(builder.Configuration, builder.Environment);
        builder.Services.AddObservabilityTestAccessors();

        await using var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.MapGet("/captured", () => Results.Ok());
        await app.StartAsync();

        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/captured");
        response.EnsureSuccessStatusCode();
        var capture = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var readablePayload = Encoding.UTF8.GetString(capture.Payload);

        Assert.Equal("/i/v1/logs", capture.Path);
        Assert.Equal($"Bearer {fakeToken}", capture.Authorization);
        Assert.Equal("application/x-protobuf", capture.ContentType);
        Assert.Contains("saas-api", readablePayload, StringComparison.Ordinal);
        Assert.Contains("deployment.environment.name", readablePayload, StringComparison.Ordinal);
        Assert.Contains("contract-test", readablePayload, StringComparison.Ordinal);
        Assert.Contains("/captured", readablePayload, StringComparison.Ordinal);
        Assert.DoesNotContain(fakeToken, readablePayload, StringComparison.Ordinal);
    }

    private sealed record CapturedOtlpRequest(
        string Path,
        string Authorization,
        string? ContentType,
        byte[] Payload);
}
