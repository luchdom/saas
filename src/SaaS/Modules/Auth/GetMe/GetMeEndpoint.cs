using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.GetMe;

public sealed class GetMeEndpoint(IMediator mediator) : EndpointWithoutRequest<GetMeResponse>
{
    public override void Configure()
    {
        Get("/api/me");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetMeQuery(), ct);
        await this.SendResultAsync(result, GetMeResponse.FromProfile, ct);
    }
}
