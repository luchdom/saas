namespace SaaS.Infrastructure.Authentication;

public interface IPlatformAccessAccessor
{
    PlatformAccessContext? Current { get; }
}
