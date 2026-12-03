using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.GetTasks;

public sealed class GetTasksEndpoint(IMediator mediator) : EndpointWithoutRequest<IReadOnlyList<GetTasksResponse>>
{
    public override void Configure()
    {
        Get("/api/tasks");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetTasksQuery(), ct);
        await this.SendResultAsync(result, GetTasksResponse.FromItems, ct);
    }
}
