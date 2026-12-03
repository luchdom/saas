using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.EndAssistedAccess;

public sealed class EndAssistedAccessHandler(IAssistedAccessService assistedAccessService)
    : IRequestHandler<EndAssistedAccessCommand, Result<AssistedAccessSession>>
{
    public Task<Result<AssistedAccessSession>> Handle(
        EndAssistedAccessCommand request,
        CancellationToken cancellationToken) =>
        assistedAccessService.EndAsync(request.SessionId, cancellationToken);
}
