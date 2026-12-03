using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed record StartAssistedAccessCommand(
    Guid TenantId,
    string TargetUserId,
    string Reason,
    int? DurationMinutes) : IRequest<Result<AssistedAccessSession>>;
