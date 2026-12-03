namespace SaaS.Infrastructure.Email;

public enum EmailDeliveryStatus
{
    Sent,
    Skipped,
    Failed
}

public sealed record EmailDeliveryResult(EmailDeliveryStatus Status)
{
    public static readonly EmailDeliveryResult Sent = new(EmailDeliveryStatus.Sent);
    public static readonly EmailDeliveryResult Skipped = new(EmailDeliveryStatus.Skipped);
    public static readonly EmailDeliveryResult Failed = new(EmailDeliveryStatus.Failed);
}
