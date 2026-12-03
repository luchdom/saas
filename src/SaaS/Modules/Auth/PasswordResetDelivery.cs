namespace SaaS.Modules.Auth;

internal sealed record PasswordResetDelivery(string UserId, int Attempt);
