using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.EndAssistedAccess;

public sealed record EndAssistedAccessCommand(Guid SessionId)
    : IRequest<Result<AssistedAccessSession>>;
