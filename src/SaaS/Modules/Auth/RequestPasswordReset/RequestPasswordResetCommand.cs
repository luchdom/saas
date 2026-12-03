using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.RequestPasswordReset;

public sealed record RequestPasswordResetCommand(string Email) : IRequest<Result>;
