using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ListCatalogTaxRates;

internal sealed record ListCatalogTaxRatesQuery : IRequest<Result<IReadOnlyList<CatalogTaxRate>>>;
