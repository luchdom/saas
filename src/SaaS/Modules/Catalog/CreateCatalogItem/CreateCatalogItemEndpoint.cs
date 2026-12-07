using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.CreateCatalogItem;

public sealed class CreateCatalogItemEndpoint(IMediator mediator) : Endpoint<CreateCatalogItemRequest, ManagedCatalogItemResponse>
{
    public override void Configure()
    {
        Post("/api/catalog/manage/items");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateCatalogItemRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateCatalogItemCommand(request.RequestId, request.ToInput()), ct);
        await this.SendResultAsync(result, ManagedCatalogItemResponse.FromModel, ct);
    }
}
