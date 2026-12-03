using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tenants.GetMyTenants;

public sealed record GetMyTenantsQuery : IRequest<Result<IReadOnlyList<MyTenantMembership>>>;
