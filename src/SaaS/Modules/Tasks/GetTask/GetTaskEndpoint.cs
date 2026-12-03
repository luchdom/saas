using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.GetTask;

public sealed class GetTaskEndpoint(IMediator mediator) : Endpoint<GetTaskRequest, GetTaskResponse>
{
    public override void Configure()
    {
        Get("/api/tasks/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetTaskRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new GetTaskQuery(request.Id), ct);
        await this.SendResultAsync(result, GetTaskResponse.FromItem, ct);
    }
}
