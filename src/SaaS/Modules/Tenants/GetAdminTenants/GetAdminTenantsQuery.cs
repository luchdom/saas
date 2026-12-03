using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tenants.GetAdminTenants;

public sealed record GetAdminTenantsQuery() : IRequest<Result<IReadOnlyList<Tenant>>>;
