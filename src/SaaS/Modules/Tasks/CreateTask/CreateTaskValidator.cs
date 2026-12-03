using FastEndpoints;
using FluentValidation;

namespace SaaS.Modules.Tasks.CreateTask;

public sealed class CreateTaskValidator : Validator<CreateTaskRequest>
{
    public CreateTaskValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Description)
            .MaximumLength(1000);
    }
}
