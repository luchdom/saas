using Ardalis.Result;
using MediatR;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetAssistedAccessTenants;

public sealed record GetAssistedAccessTenantsQuery
    : IRequest<Result<IReadOnlyList<Tenant>>>;
