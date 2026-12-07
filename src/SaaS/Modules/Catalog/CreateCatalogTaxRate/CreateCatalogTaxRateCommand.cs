using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.CreateCatalogTaxRate;

internal sealed record CreateCatalogTaxRateCommand(string? Name, decimal? Rate) : IRequest<Result<CatalogTaxRate>>;
