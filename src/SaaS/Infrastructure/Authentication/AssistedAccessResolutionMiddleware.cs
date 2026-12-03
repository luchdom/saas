using Ardalis.Result;
using Microsoft.AspNetCore.Authentication;
using OpenIddict.Validation.AspNetCore;
using SaaS.Modules.Auth;
using SaaS.Shared.Constants;

namespace SaaS.Infrastructure.Authentication;

public sealed class AssistedAccessResolutionMiddleware(RequestDelegate next)
{
    private static readonly PathString EndSessionPath = new("/api/assisted-access/session");

    public async Task InvokeAsync(HttpContext context, IAssistedAccessService assistedAccessService)
    {
        if (!context.Request.Headers.ContainsKey(HeaderNames.AssistedAccessSession))
        {
            await next(context);
            return;
        }

        var bearer = await context.AuthenticateAsync(
            OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        if (!bearer.Succeeded || bearer.Principal?.Identity?.IsAuthenticated is not true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        context.User = bearer.Principal;
        if (!AssistedAccessSessionReference.TryRead(context.Request, out var sessionId))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (HttpMethods.IsDelete(context.Request.Method) && context.Request.Path == EndSessionPath)
        {
            await next(context);
            return;
        }

        var resolution = await assistedAccessService.ResolveAsync(sessionId, context.RequestAborted);
        if (resolution.Status is not ResultStatus.Ok)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }
}
