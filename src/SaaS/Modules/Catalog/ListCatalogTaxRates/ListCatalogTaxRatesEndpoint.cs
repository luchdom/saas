using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.ListCatalogTaxRates;

public sealed class ListCatalogTaxRatesEndpoint(IMediator mediator) : EndpointWithoutRequest<ListCatalogTaxRatesResponse>
{
    public override void Configure()
    {
        Get("/api/catalog/tax-rates");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new ListCatalogTaxRatesQuery(), ct);
        await this.SendResultAsync(result, ListCatalogTaxRatesResponse.FromRates, ct);
    }
}
