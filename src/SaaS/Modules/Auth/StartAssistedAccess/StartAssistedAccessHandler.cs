using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed class StartAssistedAccessHandler(IAssistedAccessService assistedAccessService)
    : IRequestHandler<StartAssistedAccessCommand, Result<AssistedAccessSession>>
{
    public Task<Result<AssistedAccessSession>> Handle(
        StartAssistedAccessCommand request,
        CancellationToken cancellationToken) =>
        assistedAccessService.StartAsync(
            request.TenantId,
            request.TargetUserId,
            request.Reason,
            request.DurationMinutes,
            cancellationToken);
}
