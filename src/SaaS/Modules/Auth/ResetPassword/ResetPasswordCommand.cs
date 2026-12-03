using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Auth.ResetPassword;

public sealed record ResetPasswordCommand(
    string UserId,
    string Code,
    string NewPassword) : IRequest<Result>;
