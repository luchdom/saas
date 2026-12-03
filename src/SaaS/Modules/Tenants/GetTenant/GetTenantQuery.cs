using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tenants.GetTenant;

public sealed record GetTenantQuery(string Slug) : IRequest<Result<Tenant>>;
