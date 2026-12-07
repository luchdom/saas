using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.UpdateCatalogItem;

public sealed class UpdateCatalogItemEndpoint(IMediator mediator) : Endpoint<UpdateCatalogItemRequest, ManagedCatalogItemResponse>
{
    public override void Configure()
    {
        Put("/api/catalog/manage/items/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(UpdateCatalogItemRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateCatalogItemCommand(Route<Guid>("id"), request.ExpectedVersion, request.ToInput()), ct);
        await this.SendResultAsync(result, ManagedCatalogItemResponse.FromModel, ct);
    }
}
