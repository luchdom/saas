using Ardalis.Result;
using FastEndpoints;
using FluentValidation.Results;

namespace SaaS.Shared.Results;

public static class FastEndpointsResultMapper
{
    public static Task SendResultAsync<TRequest, TResponse, TValue>(
        this Endpoint<TRequest, TResponse> endpoint,
        Result<TValue> result,
        Func<TValue, TResponse> map,
        CancellationToken ct)
        where TRequest : notnull
    {
        return result.Status switch
        {
            ResultStatus.Ok => endpoint.HttpContext.Response.SendOkAsync(map(result.Value), cancellation: ct),
            ResultStatus.Created => endpoint.HttpContext.Response.SendAsync(
                map(result.Value),
                StatusCodes.Status201Created,
                cancellation: ct),
            ResultStatus.NotFound => endpoint.HttpContext.Response.SendNotFoundAsync(ct),
            ResultStatus.Forbidden => endpoint.HttpContext.Response.SendForbiddenAsync(ct),
            ResultStatus.Unauthorized => endpoint.HttpContext.Response.SendUnauthorizedAsync(ct),
            ResultStatus.Invalid => endpoint.HttpContext.Response.SendErrorsAsync(
                ToValidationFailures(result.ValidationErrors),
                StatusCodes.Status400BadRequest,
                cancellation: ct),
            ResultStatus.Conflict => endpoint.HttpContext.Response.SendAsync(
                ToErrorPayload(result.Errors),
                StatusCodes.Status409Conflict,
                cancellation: ct),
            _ => endpoint.HttpContext.Response.SendAsync(
                ToErrorPayload(result.Errors),
                StatusCodes.Status500InternalServerError,
                cancellation: ct)
        };
    }

    public static Task SendResultAsync<TResponse, TValue>(
        this EndpointWithoutRequest<TResponse> endpoint,
        Result<TValue> result,
        Func<TValue, TResponse> map,
        CancellationToken ct)
    {
        return result.Status switch
        {
            ResultStatus.Ok => endpoint.HttpContext.Response.SendOkAsync(map(result.Value), cancellation: ct),
            ResultStatus.NotFound => endpoint.HttpContext.Response.SendNotFoundAsync(ct),
            ResultStatus.Forbidden => endpoint.HttpContext.Response.SendForbiddenAsync(ct),
            ResultStatus.Unauthorized => endpoint.HttpContext.Response.SendUnauthorizedAsync(ct),
            ResultStatus.Invalid => endpoint.HttpContext.Response.SendErrorsAsync(
                ToValidationFailures(result.ValidationErrors),
                StatusCodes.Status400BadRequest,
                cancellation: ct),
            ResultStatus.Conflict => endpoint.HttpContext.Response.SendAsync(
                ToErrorPayload(result.Errors),
                StatusCodes.Status409Conflict,
                cancellation: ct),
            _ => endpoint.HttpContext.Response.SendAsync(
                ToErrorPayload(result.Errors),
                StatusCodes.Status500InternalServerError,
                cancellation: ct)
        };
    }

    private static List<ValidationFailure> ToValidationFailures(IEnumerable<ValidationError> errors)
    {
        return errors.Select(error => new ValidationFailure
        {
            PropertyName = error.Identifier ?? string.Empty,
            ErrorMessage = error.ErrorMessage
        }).ToList();
    }

    private static object ToErrorPayload(IEnumerable<string> errors)
    {
        return new
        {
            Errors = errors.ToArray()
        };
    }
}
