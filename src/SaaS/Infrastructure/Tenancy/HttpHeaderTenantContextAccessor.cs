using Ardalis.Result;
using Microsoft.Extensions.Options;
using SaaS.Modules.Tenants;
using ValidationError = Ardalis.Result.ValidationError;

namespace SaaS.Infrastructure.Tenancy;

public sealed class HttpHeaderTenantContextAccessor(
    IHttpContextAccessor httpContextAccessor,
    IOptions<TenancyOptions> options) : ITenantContextAccessor
{
    public Result<Guid> GetRequiredTenantId()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return Result<Guid>.Error("No active HTTP context is available.");
        }

        var headerName = options.Value.HeaderName;
        if (!httpContext.Request.Headers.TryGetValue(headerName, out var values) ||
            string.IsNullOrWhiteSpace(values.ToString()))
        {
            return Result<Guid>.Invalid(new ValidationError
            {
                Identifier = headerName,
                ErrorMessage = TenantErrors.MissingTenantHeader
            });
        }

        if (!Guid.TryParse(values[0], out var tenantId))
        {
            return Result<Guid>.Invalid(new ValidationError
            {
                Identifier = headerName,
                ErrorMessage = TenantErrors.InvalidTenantHeader
            });
        }

        return Result<Guid>.Success(tenantId);
    }
}
