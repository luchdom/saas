using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.GetMe;

public sealed record GetMeQuery : IRequest<Result<CurrentUserProfile>>;
