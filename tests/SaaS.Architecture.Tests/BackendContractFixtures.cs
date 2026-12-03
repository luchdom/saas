using MediatR;

namespace SaaS.Modules.TestSamples.Save;

internal sealed record SaveWorkCommand : IRequest;
internal sealed record OtherCommand : IRequest;

internal sealed class SaveWorkHandler : IRequestHandler<SaveWorkCommand>
{
    public Task Handle(SaveWorkCommand request, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class AlternateSaveWorkHandler : IRequestHandler<SaveWorkCommand>
{
    public Task Handle(SaveWorkCommand request, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class OtherHandler : IRequestHandler<OtherCommand>
{
    public Task Handle(OtherCommand request, CancellationToken cancellationToken) => Task.CompletedTask;
}
