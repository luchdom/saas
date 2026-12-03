using FastEndpoints;
using FluentValidation;

namespace SaaS.Modules.Tasks.CompleteTask;

public sealed class CompleteTaskValidator : Validator<CompleteTaskRequest>
{
    public CompleteTaskValidator()
    {
        RuleFor(request => request.Id)
            .NotEmpty();
    }
}
