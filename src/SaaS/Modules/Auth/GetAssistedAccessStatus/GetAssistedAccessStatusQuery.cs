using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.GetAssistedAccessStatus;

public sealed record GetAssistedAccessStatusQuery
    : IRequest<Result<GetAssistedAccessStatusResponse>>;
