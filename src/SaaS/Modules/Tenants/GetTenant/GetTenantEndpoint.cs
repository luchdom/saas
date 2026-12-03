using FastEndpoints;
using MediatR;
using SaaS.Infrastructure.Tenancy;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tenants.GetTenant;

public sealed class GetTenantEndpoint(
    IMediator mediator,
    ICurrentTenantAccessor currentTenantAccessor) : Endpoint<GetTenantRequest, GetTenantResponse>
{
    public override void Configure()
    {
        Get("/api/tenants/{Slug}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetTenantRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new GetTenantQuery(request.Slug), ct);
        if (result.Status == Ardalis.Result.ResultStatus.Ok)
        {
            currentTenantAccessor.SetCurrent(new TenantContext(
                result.Value.Id,
                result.Value.Slug,
                TenantResolutionSource.Route));
        }

        await this.SendResultAsync(result, GetTenantResponse.FromTenant, ct);
    }
}
