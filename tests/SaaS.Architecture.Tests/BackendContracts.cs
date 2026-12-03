using FastEndpoints;
using MediatR;

namespace SaaS.Architecture.Tests;

internal static class BackendContracts
{
    public static bool IsConcrete(Type type) => !type.IsAbstract && !type.ContainsGenericParameters;

    public static bool IsEndpoint(Type type) =>
        IsConcrete(type) && typeof(BaseEndpoint).IsAssignableFrom(type);

    public static (Type? Request, Type? Response) EndpointBinding(Type endpoint)
    {
        for (var type = endpoint.BaseType; type is not null; type = type.BaseType)
        {
            if (IsGeneric(type, typeof(Endpoint<,>)))
            {
                var arguments = type.GetGenericArguments();
                return (
                    arguments[0] == typeof(EmptyRequest) ? null : arguments[0],
                    arguments[1] == typeof(EmptyResponse) ? null : arguments[1]);
            }
        }

        throw new InvalidOperationException($"Could not find the FastEndpoints contract for {endpoint.FullName}.");
    }

    public static IEnumerable<Type> ResponseDtos(Type endpoint, Type? response)
    {
        if (response is null)
        {
            yield break;
        }

        var pending = new Stack<Type>();
        var visited = new HashSet<Type>();
        pending.Push(response);
        while (pending.TryPop(out var type))
        {
            if (!visited.Add(type))
            {
                continue;
            }

            if (type.IsArray)
            {
                pending.Push(type.GetElementType()!);
                continue;
            }

            if (type.Assembly == endpoint.Assembly)
            {
                yield return type;
            }

            foreach (var contract in type.GetInterfaces().Append(type))
            {
                if (IsGeneric(contract, typeof(IEnumerable<>)) || IsGeneric(contract, typeof(IAsyncEnumerable<>)))
                {
                    pending.Push(contract.GetGenericArguments()[0]);
                }

                if (IsGeneric(contract, typeof(IDictionary<,>)) || IsGeneric(contract, typeof(IReadOnlyDictionary<,>)))
                {
                    pending.Push(contract.GetGenericArguments()[1]);
                }
            }
        }
    }

    public static IEnumerable<(Type Message, Type HandlerInterface)> MessageBindings(IEnumerable<Type> types)
    {
        foreach (var type in types.Where(IsConcrete))
        {
            foreach (var contract in type.GetInterfaces())
            {
                if (contract == typeof(IRequest))
                {
                    yield return (type, typeof(IRequestHandler<>).MakeGenericType(type));
                }
                else if (IsGeneric(contract, typeof(IRequest<>)))
                {
                    yield return (type, typeof(IRequestHandler<,>).MakeGenericType(type, contract.GetGenericArguments()[0]));
                }
            }
        }
    }

    public static Type[] HandlerImplementations(IEnumerable<Type> types, Type handlerInterface) =>
        types.Where(type => type.IsClass && IsConcrete(type) && type.GetInterfaces().Contains(handlerInterface)).ToArray();

    private static bool IsGeneric(Type type, Type definition) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == definition;
}
