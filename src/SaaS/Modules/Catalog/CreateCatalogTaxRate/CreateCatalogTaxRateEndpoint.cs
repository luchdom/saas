using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.CreateCatalogTaxRate;

public sealed class CreateCatalogTaxRateEndpoint(IMediator mediator) : Endpoint<CreateCatalogTaxRateRequest, CatalogTaxRateResponse>
{
    public override void Configure()
    {
        Post("/api/catalog/tax-rates");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateCatalogTaxRateRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateCatalogTaxRateCommand(request.Name, request.Rate), ct);
        await this.SendResultAsync(result, CatalogTaxRateResponse.FromModel, ct);
    }
}
