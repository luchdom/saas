using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.VerifyEmail;

public sealed record VerifyEmailCommand(string UserId, string Token)
    : IRequest<Result<AuthUser>>;
