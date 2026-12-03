using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tenants.GetCurrentTenant;

public sealed class GetCurrentTenantEndpoint(IMediator mediator) : EndpointWithoutRequest<GetCurrentTenantResponse>
{
    public override void Configure()
    {
        Get("/api/me/current-tenant");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetCurrentTenantQuery(), ct);
        await this.SendResultAsync(result, GetCurrentTenantResponse.FromContext, ct);
    }
}
