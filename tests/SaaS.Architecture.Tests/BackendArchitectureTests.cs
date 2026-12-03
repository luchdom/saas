using FastEndpoints;
using MediatR;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Fixtures = SaaS.Modules.TestSamples.Save;

namespace SaaS.Architecture.Tests;

public sealed class BackendArchitectureTests
{
    private static readonly Lazy<BackendSourceFile[]> SourceFiles = new(BackendSourceFile.ReadAll);
    private static readonly Lazy<ILookup<string, (BackendSourceFile File, BaseTypeDeclarationSyntax Declaration)>> Declarations =
        new(() => IndexDeclarations(SourceFiles.Value));
    private static readonly Type[] ApplicationTypes = typeof(global::Program).Assembly.GetTypes()
        .OrderBy(type => type.FullName, StringComparer.Ordinal)
        .ToArray();
    private static readonly Type[] ApplicationEndpoints = ApplicationTypes.Where(BackendContracts.IsEndpoint).ToArray();

    [Fact]
    public void Handwritten_backend_source_has_at_most_one_top_level_class_per_file()
    {
        var files = SourceFiles.Value;
        Assert.NotEmpty(files);
        Assert.Contains(files, file => file.Declarations.Any(IsTopLevel));

        AssertNoViolations(files.Select(ClassLayoutViolation));
    }

    [Fact]
    public void Bound_application_requests_are_top_level_request_records_in_matching_files()
    {
        var requests = ApplicationEndpoints
            .Select(endpoint => (Endpoint: endpoint, BackendContracts.EndpointBinding(endpoint).Request))
            .Where(binding => binding.Request is not null)
            .ToArray();
        Assert.NotEmpty(requests);

        AssertNoViolations(requests.Select(binding =>
            DtoViolation(binding.Endpoint, binding.Request!, "Request")));
    }

    [Fact]
    public void Bound_application_responses_are_top_level_response_records_in_matching_files()
    {
        var responses = ApplicationEndpoints.SelectMany(endpoint =>
            BackendContracts.ResponseDtos(endpoint, BackendContracts.EndpointBinding(endpoint).Response)
                .Select(dto => (Endpoint: endpoint, Dto: dto)))
            .ToArray();
        Assert.NotEmpty(responses);

        AssertNoViolations(responses.Select(binding =>
            DtoViolation(binding.Endpoint, binding.Dto, "Response")));
    }

    [Fact]
    public void Fast_endpoints_have_matching_names_namespaces_and_use_case_files()
    {
        Assert.NotEmpty(ApplicationEndpoints);

        AssertNoViolations(ApplicationEndpoints.Select(endpoint =>
            CheckDeclaration(Declarations.Value, endpoint, EndpointViolation)));
    }

    [Fact]
    public void Mediatr_messages_are_records_with_one_matching_handler_in_the_same_use_case()
    {
        var bindings = BackendContracts.MessageBindings(ApplicationTypes).ToArray();
        Assert.NotEmpty(bindings);

        AssertNoViolations(bindings.GroupBy(binding => binding.Message).Select(group =>
        {
            var messageBindings = group.ToArray();
            return messageBindings.Length == 1
                ? MessageViolation(group.Key, messageBindings[0].HandlerInterface, ApplicationTypes, Declarations.Value)
                : $"{group.Key.FullName} must implement one MediatR request contract, found {messageBindings.Length}.";
        }));
    }

    [Theory]
    [InlineData("FindRequest.cs", "namespace Example; public sealed record FindRequest;", true)]
    [InlineData("FindRequest.cs", "namespace Example; public sealed record class FindRequest;", true)]
    [InlineData("FindRequest.cs", "namespace Example; public sealed class FindRequest;", false)]
    [InlineData("FindRequest.cs", "namespace Example; public record struct FindRequest;", false)]
    [InlineData("Find.cs", "namespace Example; public sealed record Find;", false)]
    [InlineData("Other.cs", "namespace Example; public sealed record FindRequest;", false)]
    public void Request_rule_checks_the_declaration_and_filename(string path, string source, bool passes)
    {
        var file = BackendSourceFile.Parse(path, source)!;
        Assert.Equal(passes, RecordViolation(file, Assert.Single(file.Declarations), "Request DTO", "Request") is null);
    }

    [Theory]
    [InlineData("FindResponse.cs", "public sealed record FindResponse;", true)]
    [InlineData("FindResponse.cs", "public sealed class FindResponse;", false)]
    [InlineData("FindResponse.cs", "public record struct FindResponse;", false)]
    [InlineData("FindResult.cs", "public sealed record FindResult;", false)]
    [InlineData("Other.cs", "public sealed record FindResponse;", false)]
    [InlineData("FindResponse.cs", "public class Container { public sealed record FindResponse; }", false)]
    public void Response_rule_checks_the_declaration_and_filename(string path, string source, bool passes)
    {
        var file = BackendSourceFile.Parse(path, source)!;
        Assert.Equal(passes, RecordViolation(file, file.Declarations.Last(), "Response DTO", "Response") is null);
    }

    [Theory]
    [InlineData("src/SaaS/Modules/Example/Find/FindEndpoint.cs", "SaaS.Modules.Example.Find", "FindEndpoint", true)]
    [InlineData("src/SaaS/Modules/Example/Find/FindEndpoint.cs", "SaaS.Modules.Example.Other", "FindEndpoint", false)]
    [InlineData("src/SaaS/Modules/Example/Find/Other.cs", "SaaS.Modules.Example.Find", "FindEndpoint", false)]
    [InlineData("src/SaaS/Modules/Example/Find/FinderEndpoint.cs", "SaaS.Modules.Example.Find", "FinderEndpoint", false)]
    [InlineData("src/SaaS/Modules/Example/FindEndpoint.cs", "SaaS.Modules.Example", "FindEndpoint", false)]
    public void Endpoint_rule_checks_the_slice_layout(string path, string scope, string name, bool passes)
    {
        var file = BackendSourceFile.Parse(path, $"namespace {scope}; public sealed class {name};")!;
        Assert.Equal(passes, EndpointViolation(file, Assert.Single(file.Declarations)) is null);
    }

    [Theory]
    [InlineData("class Query { private class Helper; }", true)]
    [InlineData("class Query; interface IQuery; record struct Value;", true)]
    [InlineData("class Query; class Result;", false)]
    [InlineData("class Query;\n#if NET10_0_OR_GREATER\nclass Result;\n#endif", false)]
    [InlineData("namespace Example; class Query; sealed record Result;", false)]
    [InlineData("namespace First { record Query; } namespace Second { record Result; }", false)]
    public void File_layout_rule_counts_top_level_classes_and_record_classes(string source, bool passes)
    {
        var file = BackendSourceFile.Parse("Example.cs", source)!;
        Assert.Equal(passes, ClassLayoutViolation(file) is null);
    }

    [Fact]
    public void Generated_source_is_excluded()
    {
        Assert.Null(BackendSourceFile.Parse("Generated.cs", "// <auto-generated />\nclass Item; class Other;"));
    }

    [Fact]
    public void Binding_discovery_uses_the_actual_type_and_ignores_the_framework_empty_request()
    {
        Assert.Equal(typeof(Input), BackendContracts.EndpointBinding(typeof(RenamedOperation)).Request);
        Assert.Null(BackendContracts.EndpointBinding(typeof(EmptyEndpoint)).Request);
    }

    [Fact]
    public void Response_discovery_follows_inherited_bindings_and_collection_elements()
    {
        var endpoint = typeof(CollectionEndpoint);
        var binding = BackendContracts.EndpointBinding(endpoint);
        Assert.Equal(typeof(IReadOnlyList<Output[]>), binding.Response);
        Assert.Equal([typeof(Output)], BackendContracts.ResponseDtos(endpoint, binding.Response));

        var source = BackendSourceFile.Parse("Output.cs",
            "namespace SaaS.Architecture.Tests; public sealed class BackendArchitectureTests { private sealed class Output; }")!;
        var violation = CheckDeclaration(IndexDeclarations([source]), typeof(Output),
            (file, declaration) => RecordViolation(file, declaration, "Response DTO", "Response"));
        Assert.Contains("top-level record class", violation);
    }

    [Fact]
    public void Response_discovery_ignores_explicit_empty_and_framework_owned_responses()
    {
        var empty = typeof(ExplicitEmptyEndpoint);
        Assert.Null(BackendContracts.EndpointBinding(empty).Response);
        Assert.Empty(BackendContracts.ResponseDtos(empty, BackendContracts.EndpointBinding(empty).Response));

        var frameworkOwned = typeof(FrameworkResponseEndpoint);
        var binding = BackendContracts.EndpointBinding(frameworkOwned);
        Assert.Equal(typeof(ErrorResponse), binding.Response);
        Assert.Empty(BackendContracts.ResponseDtos(frameworkOwned, binding.Response));
    }

    [Fact]
    public void Discovery_selects_concrete_endpoints_even_if_they_lack_the_endpoint_suffix()
    {
        var types = new[] { typeof(RenamedOperation), typeof(IntermediateEndpoint<>), typeof(Input) };
        Assert.Equal(typeof(RenamedOperation), Assert.Single(types, BackendContracts.IsEndpoint));
    }

    [Theory]
    [InlineData(typeof(ReadWorkQuery), typeof(IRequestHandler<ReadWorkQuery, int>))]
    [InlineData(typeof(Fixtures.SaveWorkCommand), typeof(IRequestHandler<Fixtures.SaveWorkCommand>))]
    [InlineData(typeof(RenamedOperationMessage), typeof(IRequestHandler<RenamedOperationMessage>))]
    public void Message_discovery_uses_mediatr_interfaces(Type message, Type handlerInterface)
    {
        var binding = Assert.Single(BackendContracts.MessageBindings([message, typeof(UnboundCommand)]));
        Assert.Equal((message, handlerInterface), binding);
    }

    [Fact]
    public void Message_and_handler_rule_accepts_only_one_matching_closed_handler_in_the_same_slice()
    {
        var message = typeof(Fixtures.SaveWorkCommand);
        var handler = typeof(Fixtures.SaveWorkHandler);
        var unusedHandler = typeof(Fixtures.OtherHandler);
        var unexpectedlyNamed = typeof(Fixtures.AlternateSaveWorkHandler);
        var contract = typeof(IRequestHandler<Fixtures.SaveWorkCommand>);
        const string scope = "namespace SaaS.Modules.TestSamples.Save; ";
        const string slice = "src/SaaS/Modules/TestSamples/Save/";
        const string globalFolder = "src/SaaS/UseCases/Save/";

        BackendSourceFile Source(string path, string declaration) =>
            BackendSourceFile.Parse(path, scope + declaration)!;

        var messageSource = Source(slice + "SaveWorkCommand.cs", "internal sealed record SaveWorkCommand;");
        var handlerSource = Source(slice + "SaveWorkHandler.cs", "internal sealed class SaveWorkHandler;");
        var declarations = IndexDeclarations([messageSource, handlerSource]);

        Assert.Null(MessageViolation(message, contract, [handler, unusedHandler], declarations));
        Assert.Contains("use-case folder with a matching namespace", MessageViolation(message, contract, [handler],
            IndexDeclarations([
                Source(globalFolder + "SaveWorkCommand.cs", "internal sealed record SaveWorkCommand;"),
                Source(globalFolder + "SaveWorkHandler.cs", "internal sealed class SaveWorkHandler;")
            ])));
        Assert.Contains("found 0", MessageViolation(message, contract, [unusedHandler], declarations));
        Assert.Contains("found 2", MessageViolation(message, contract, [handler, unexpectedlyNamed], declarations));
        Assert.Contains("SaveWorkHandler.cs", MessageViolation(message, contract, [unexpectedlyNamed],
            IndexDeclarations([messageSource, Source(slice + "AlternateSaveWorkHandler.cs", "internal sealed class AlternateSaveWorkHandler;")])));
        Assert.Contains("same folder", MessageViolation(message, contract, [handler],
            IndexDeclarations([messageSource, Source("elsewhere/SaveWorkHandler.cs", "internal sealed class SaveWorkHandler;")])));
        Assert.Contains("same folder", MessageViolation(message, contract, [handler],
            IndexDeclarations([messageSource, Source(slice + "Other.cs", "internal sealed class SaveWorkHandler;")])));
        Assert.Contains("top-level record class", MessageViolation(message, contract, [handler],
            IndexDeclarations([Source(slice + "SaveWorkCommand.cs", "internal sealed class SaveWorkCommand;"), handlerSource])));
        Assert.Contains("one handwritten source declaration", MessageViolation(message, contract, [handler],
            IndexDeclarations([messageSource])));
    }

    private static string? ClassLayoutViolation(BackendSourceFile file)
    {
        var classes = file.Declarations.Where(declaration => IsTopLevel(declaration) &&
            declaration.Kind() is SyntaxKind.ClassDeclaration or SyntaxKind.RecordDeclaration)
            .Select(declaration => declaration.Identifier.ValueText)
            .ToArray();
        return classes.Length <= 1
            ? null
            : $"One class per file rule: {file.RelativePath} declares {string.Join(", ", classes)}.";
    }

    private static string? DtoViolation(Type endpoint, Type dto, string suffix)
    {
        var violation = CheckDeclaration(Declarations.Value, dto,
            (file, declaration) => RecordViolation(file, declaration, $"{suffix} DTO", suffix));
        return violation is null ? null : $"{endpoint.FullName} binds {dto}: {violation}";
    }

    private static string? RecordViolation(
        BackendSourceFile file,
        BaseTypeDeclarationSyntax declaration,
        string role,
        params string[] suffixes)
    {
        var name = declaration.Identifier.ValueText;
        return IsTopLevel(declaration) &&
               declaration.IsKind(SyntaxKind.RecordDeclaration) &&
               suffixes.Any(suffix => name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal)) &&
               string.Equals(Path.GetFileName(file.RelativePath), name + ".cs", StringComparison.Ordinal)
            ? null
            : $"{role} rule: {file.RelativePath} declares {name}, which must be a top-level record class " +
              $"with a {string.Join(" or ", suffixes)} suffix in its matching .cs file.";
    }

    private static string? EndpointViolation(BackendSourceFile file, BaseTypeDeclarationSyntax declaration)
    {
        if (UseCaseName(file, declaration) is { } useCase &&
            IsTopLevel(declaration) &&
            declaration.Identifier.ValueText == useCase + "Endpoint" &&
            Path.GetFileName(file.RelativePath) == useCase + "Endpoint.cs")
        {
            return null;
        }

        return $"FastEndpoints layout rule: {file.RelativePath} declares {MetadataName(declaration)}. " +
               "Put the top-level <UseCase>Endpoint in Modules/<Module>/<UseCase>/<UseCase>Endpoint.cs " +
               "and use the matching SaaS.Modules.<Module>.<UseCase> namespace.";
    }

    private static string? MessageViolation(
        Type message,
        Type handlerInterface,
        IEnumerable<Type> types,
        ILookup<string, (BackendSourceFile File, BaseTypeDeclarationSyntax Declaration)> declarations) =>
        CheckDeclaration(declarations, message, (messageFile, messageDeclaration) =>
        {
            var messageViolation = RecordViolation(messageFile, messageDeclaration, "MediatR message", "Command", "Query");
            if (messageViolation is not null)
            {
                return messageViolation;
            }

            if (UseCaseName(messageFile, messageDeclaration) is null)
            {
                return $"MediatR message rule: {messageFile.RelativePath} must be in a Modules/<Module>/<UseCase>/ " +
                       "use-case folder with a matching namespace.";
            }

            var handlers = BackendContracts.HandlerImplementations(types, handlerInterface);
            if (handlers.Length != 1)
            {
                return $"MediatR handler rule: {message.FullName} requires one concrete {handlerInterface}, " +
                       $"found {handlers.Length}: {string.Join(", ", handlers.Select(handler => handler.FullName))}.";
            }

            var suffix = message.Name.EndsWith("Command", StringComparison.Ordinal) ? "Command" : "Query";
            var handlerName = message.Name[..^suffix.Length] + "Handler";
            return CheckDeclaration(declarations, handlers[0], (handlerFile, handlerDeclaration) =>
                IsTopLevel(handlerDeclaration) &&
                handlerDeclaration.Identifier.ValueText == handlerName &&
                Path.GetFileName(handlerFile.RelativePath) == handlerName + ".cs" &&
                Path.GetDirectoryName(handlerFile.RelativePath) == Path.GetDirectoryName(messageFile.RelativePath) &&
                DeclaredNamespace(handlerDeclaration) == DeclaredNamespace(messageDeclaration)
                    ? null
                    : $"MediatR handler rule: {handlerFile.RelativePath} must declare a top-level {handlerName} " +
                      $"in {handlerName}.cs in the same folder and namespace as {messageFile.RelativePath}.");
        });

    private static string? CheckDeclaration(
        ILookup<string, (BackendSourceFile File, BaseTypeDeclarationSyntax Declaration)> declarations,
        Type type,
        Func<BackendSourceFile, BaseTypeDeclarationSyntax, string?> check)
    {
        var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        var matches = declarations[definition.FullName!].ToArray();
        if (matches.Length == 1)
        {
            return check(matches[0].File, matches[0].Declaration);
        }

        var locations = string.Join(", ", matches.Select(match => match.File.RelativePath));
        return $"{definition.FullName} must have one handwritten source declaration, found {matches.Length}. {locations}";
    }

    private static ILookup<string, (BackendSourceFile File, BaseTypeDeclarationSyntax Declaration)> IndexDeclarations(
        IEnumerable<BackendSourceFile> files) =>
        files.SelectMany(file => file.Declarations.Select(declaration => (File: file, Declaration: declaration)))
            .ToLookup(entry => MetadataName(entry.Declaration), StringComparer.Ordinal);

    private static void AssertNoViolations(IEnumerable<string?> violations)
    {
        var failures = violations.OfType<string>().ToArray();
        Assert.True(failures.Length == 0, string.Join(Environment.NewLine, failures));
    }

    private static bool IsTopLevel(BaseTypeDeclarationSyntax declaration) =>
        declaration.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax;

    private static string? UseCaseName(BackendSourceFile file, BaseTypeDeclarationSyntax declaration) =>
        file.RelativePath.Split('/') is ["src", "SaaS", "Modules", var module, var useCase, _] &&
        useCase is not ("Data" or "Services") &&
        DeclaredNamespace(declaration) == $"SaaS.Modules.{module}.{useCase}"
            ? useCase
            : null;

    private static string DeclaredNamespace(BaseTypeDeclarationSyntax declaration) =>
        string.Join(".", declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
            .Select(scope => string.Concat(scope.Name.DescendantTokens().Select(token => token.ValueText))));

    private static string MetadataName(BaseTypeDeclarationSyntax declaration)
    {
        var typeNames = declaration.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().Append(declaration)
            .Select(type => type is TypeDeclarationSyntax { Arity: > 0 } generic
                ? $"{type.Identifier.ValueText}`{generic.Arity}"
                : type.Identifier.ValueText);
        var scope = DeclaredNamespace(declaration);
        var name = string.Join("+", typeNames);
        return scope.Length == 0 ? name : $"{scope}.{name}";
    }

    private sealed class Input;
    private sealed class Output;
    private sealed record ReadWorkQuery : IRequest<int>;
    private sealed record RenamedOperationMessage : IRequest;
    private sealed record UnboundCommand;

    private abstract class IntermediateEndpoint<TRequest> : Endpoint<TRequest> where TRequest : notnull;

    private sealed class RenamedOperation : IntermediateEndpoint<Input>
    {
        public override void Configure() => Get("/architecture-test");
    }

    private abstract class IntermediateCollectionEndpoint<TItem> : EndpointWithoutRequest<IReadOnlyList<TItem[]>>;

    private sealed class CollectionEndpoint : IntermediateCollectionEndpoint<Output>
    {
        public override void Configure() => Get("/architecture-test");
    }

    private sealed class EmptyEndpoint : EndpointWithoutRequest
    {
        public override void Configure() => Get("/architecture-test");
    }

    private sealed class ExplicitEmptyEndpoint : EndpointWithoutRequest<EmptyResponse>
    {
        public override void Configure() => Get("/architecture-test");
    }

    private sealed class FrameworkResponseEndpoint : EndpointWithoutRequest<ErrorResponse>
    {
        public override void Configure() => Get("/architecture-test");
    }
}
