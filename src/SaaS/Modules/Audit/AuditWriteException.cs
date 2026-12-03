namespace SaaS.Modules.Audit;

public sealed class AuditWriteException(string message, Exception innerException)
    : Exception(message, innerException);
