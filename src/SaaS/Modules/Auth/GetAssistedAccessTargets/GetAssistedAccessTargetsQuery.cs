using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.GetAssistedAccessTargets;

public sealed record GetAssistedAccessTargetsQuery(Guid TenantId)
    : IRequest<Result<IReadOnlyList<AssistedAccessTarget>>>;
