using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.Register;

public sealed record RegisterAccountCommand(string DisplayName, string Email, string Password)
    : IRequest<Result<AuthUser>>;
