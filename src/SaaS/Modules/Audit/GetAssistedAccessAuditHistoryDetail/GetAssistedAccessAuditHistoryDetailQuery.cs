using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Audit.GetAssistedAccessAuditHistoryDetail;

public sealed record GetAssistedAccessAuditHistoryDetailQuery(Guid RecordId)
    : IRequest<Result<AssistedAccessAuditHistoryDetailResponse>>;
