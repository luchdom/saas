using System.Threading.Channels;

namespace SaaS.Modules.Auth;

public sealed class PasswordResetEmailDeliveryQueue
{
    internal const string DummyUserId = "password-reset-dummy-user";
    private const int MaximumCooldownEntries = 4096;
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);
    private readonly Channel<PasswordResetDelivery> channel;
    private readonly Dictionary<string, DateTimeOffset> nextAllowed = [];
    private readonly Lock gate = new();

    public PasswordResetEmailDeliveryQueue(int capacity = 64)
    {
        channel = Channel.CreateBounded<PasswordResetDelivery>(
            new BoundedChannelOptions(Math.Max(1, capacity))
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                AllowSynchronousContinuations = false
            });
    }

    public bool TryEnqueue(string userId, bool eligible, DateTimeOffset now)
    {
        lock (gate)
        {
            var coolingDown = nextAllowed.TryGetValue(userId, out var next) && next > now;
            if (nextAllowed.Count >= MaximumCooldownEntries && !coolingDown)
            {
                foreach (var expired in nextAllowed
                             .Where(entry => entry.Value <= now)
                             .Select(entry => entry.Key)
                             .ToArray())
                {
                    nextAllowed.Remove(expired);
                }
            }
            if (!eligible || coolingDown ||
                nextAllowed.Count >= MaximumCooldownEntries ||
                !channel.Writer.TryWrite(new PasswordResetDelivery(userId, 1)))
            {
                return false;
            }

            nextAllowed[userId] = now.Add(Cooldown);
            return true;
        }
    }

    internal bool TryRetry(PasswordResetDelivery delivery) =>
        channel.Writer.TryWrite(delivery);

    internal IAsyncEnumerable<PasswordResetDelivery> ReadAllAsync(
        CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
