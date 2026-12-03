using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Audit.GetAssistedAccessAuditHistoryDetail;

public sealed class GetAssistedAccessAuditHistoryDetailEndpoint(IMediator mediator)
    : Endpoint<GetAssistedAccessAuditHistoryDetailRequest, AssistedAccessAuditHistoryDetailResponse>
{
    public override void Configure()
    {
        Get("/api/assisted-access/audit-history/{recordId:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(GetAssistedAccessAuditHistoryDetailRequest req, CancellationToken ct) =>
        await this.SendResultAsync(await mediator.Send(new GetAssistedAccessAuditHistoryDetailQuery(req.RecordId), ct),
            static response => response, ct);
}
