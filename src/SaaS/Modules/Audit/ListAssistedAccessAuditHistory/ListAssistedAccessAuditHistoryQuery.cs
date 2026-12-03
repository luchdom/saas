using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed record ListAssistedAccessAuditHistoryQuery(ListAssistedAccessAuditHistoryRequest Request)
    : IRequest<Result<AssistedAccessAuditHistoryResponse>>;
