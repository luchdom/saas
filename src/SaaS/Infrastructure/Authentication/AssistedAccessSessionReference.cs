using Microsoft.Extensions.Primitives;
using SaaS.Shared.Constants;

namespace SaaS.Infrastructure.Authentication;

public static class AssistedAccessSessionReference
{
    public static bool TryRead(HttpRequest request, out Guid sessionId)
    {
        sessionId = Guid.Empty;
        if (!request.Headers.TryGetValue(HeaderNames.AssistedAccessSession, out StringValues values) ||
            values.Count != 1)
        {
            return false;
        }

        var value = values[0];
        return value is { Length: 36 } && Guid.TryParseExact(value, "D", out sessionId);
    }
}
