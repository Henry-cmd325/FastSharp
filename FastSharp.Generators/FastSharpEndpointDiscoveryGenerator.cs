using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace FastSharp.Generators;

/// <summary>
/// Finds every endpoint (a class that implements <c>FastSharp.Modules.IEndpoint</c>) and every endpoint group
/// (a static class with <c>public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)</c>) and emits the code
/// that maps them. An endpoint goes into the closest group whose namespace contains its own; groups nest the same way.
/// </summary>
[Generator]
public sealed class FastSharpEndpointDiscoveryGenerator : IIncrementalGenerator
{
    private const string EndpointInterfaceName = "FastSharp.Modules.IEndpoint";
    private const string RouteGroupBuilderName = "Microsoft.AspNetCore.Routing.RouteGroupBuilder";
    private const string EndpointRouteBuilderName = "Microsoft.AspNetCore.Routing.IEndpointRouteBuilder";

    private static readonly string[] HttpMapMethods = ["MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch"];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var classes = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, ct) => Describe(syntaxContext, ct))
            .Where(static info => info is not null)
            .Collect();

        var assemblyName = context.CompilationProvider.Select(static (compilation, _) =>
            (compilation.AssemblyName ?? string.Empty, compilation.GetTypeByMetadataName(EndpointInterfaceName) is not null));

        context.RegisterSourceOutput(classes.Combine(assemblyName), static (spc, source) =>
        {
            var (name, referencesFastSharp) = source.Right;

            // FastSharp.Modules references this generator only to pack it; it has no endpoints of its own.
            if (!referencesFastSharp || name == "FastSharp.Modules")
            {
                return;
            }

            Execute(spc, source.Left!);
        });
    }

    private static ClassInfo? Describe(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol symbol)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        var endpointInterface = compilation.GetTypeByMetadataName(EndpointInterfaceName);
        if (endpointInterface is null)
        {
            return null;
        }

        var fullName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var @namespace = symbol.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : string.Empty;
        var location = declaration.Identifier.GetLocation();

        if (symbol.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, endpointInterface)))
        {
            var problem = GetEndpointProblem(symbol);
            if (problem is not null)
            {
                return new ClassInfo(ClassKind.InvalidEndpoint, fullName, @namespace, location, problem, null, []);
            }

            var routes = FindMapMethods(symbol)
                .SelectMany(method => FindRoutes(method, compilation, cancellationToken))
                .ToImmutableArray();
            return new ClassInfo(ClassKind.Endpoint, fullName, @namespace, location, null, null, routes);
        }

        if (!symbol.IsStatic)
        {
            return null;
        }

        var mapMethods = FindMapMethods(symbol).ToArray();
        var groupMap = mapMethods.FirstOrDefault(IsGroupMap);
        if (groupMap is not null && GetAccessProblem(symbol) is null)
        {
            var prefix = FindGroupPrefix(groupMap, compilation, cancellationToken);
            return new ClassInfo(ClassKind.Group, fullName, @namespace, location, null, prefix, []);
        }

        var looksLikeGroup = symbol.Name.EndsWith("Group", StringComparison.Ordinal)
            || mapMethods.Any(m => m.Parameters.Length > 0 && m.Parameters[0].Type.ToDisplayString() == EndpointRouteBuilderName);
        return looksLikeGroup
            ? new ClassInfo(ClassKind.NearMissGroup, fullName, @namespace, location, null, null, [])
            : null;
    }

    private static IEnumerable<IMethodSymbol> FindMapMethods(INamedTypeSymbol symbol) =>
        symbol.GetMembers("Map").OfType<IMethodSymbol>().Where(static m => m.IsStatic);

    private static bool IsGroupMap(IMethodSymbol method) =>
        method.DeclaredAccessibility == Accessibility.Public
        && !method.IsGenericMethod
        && method.ReturnType.ToDisplayString() == RouteGroupBuilderName
        && method.Parameters.Length == 1
        && method.Parameters[0].Type.ToDisplayString() == EndpointRouteBuilderName;

    private static string? GetEndpointProblem(INamedTypeSymbol symbol)
    {
        if (symbol.IsAbstract)
        {
            return "it is abstract";
        }

        for (var type = symbol; type is not null; type = type.ContainingType)
        {
            if (type.IsGenericType)
            {
                return "it is generic or nested in a generic type";
            }
        }

        return GetAccessProblem(symbol);
    }

    private static string? GetAccessProblem(INamedTypeSymbol symbol)
    {
        for (var type = symbol; type is not null; type = type.ContainingType)
        {
            if (type.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal)
            {
                return "it is not visible to the rest of its assembly";
            }
        }

        return null;
    }

    private static string? FindGroupPrefix(IMethodSymbol method, Compilation compilation, CancellationToken cancellationToken)
    {
        var prefixes = FindInvocations(method, compilation, cancellationToken)
            .Where(static i => i.Name == "MapGroup")
            .ToArray();

        // A group whose prefix is not one constant string cannot take part in the duplicate route check.
        return prefixes.Length == 1 ? prefixes[0].Pattern : null;
    }

    private static IEnumerable<RouteInfo> FindRoutes(IMethodSymbol method, Compilation compilation, CancellationToken cancellationToken) =>
        FindInvocations(method, compilation, cancellationToken)
            .Where(static i => i.Pattern is not null && HttpMapMethods.Contains(i.Name))
            .Select(static i => new RouteInfo(i.Name.Substring(3).ToUpperInvariant(), i.Pattern!, i.Location));

    private static IEnumerable<(string Name, string? Pattern, Location Location)> FindInvocations(
        IMethodSymbol method, Compilation compilation, CancellationToken cancellationToken)
    {
        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax(cancellationToken);
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);

            foreach (var invocation in syntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                var name = invocation.Expression switch
                {
                    MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
                    IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
                    _ => null,
                };

                if (name is null || invocation.ArgumentList.Arguments.Count == 0)
                {
                    continue;
                }

                var constant = model.GetConstantValue(invocation.ArgumentList.Arguments[0].Expression, cancellationToken);
                yield return (name, constant is { HasValue: true, Value: string pattern } ? pattern : null, invocation.GetLocation());
            }
        }
    }

    private static void Execute(SourceProductionContext context, ImmutableArray<ClassInfo?> rawClasses)
    {
        // Partial classes produce one entry per declaration; keep one per type.
        var classes = rawClasses
            .Where(static c => c is not null)
            .Select(static c => c!)
            .GroupBy(static c => c.FullName, StringComparer.Ordinal)
            .Select(static g => g.OrderByDescending(static c => c.Routes.Length).First())
            .OrderBy(static c => c.FullName, StringComparer.Ordinal)
            .ToArray();

        foreach (var invalid in classes.Where(static c => c.Kind == ClassKind.InvalidEndpoint))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.EndpointCannotBeMapped, invalid.Location, invalid.FullName, invalid.Problem));
        }

        foreach (var nearMiss in classes.Where(static c => c.Kind == ClassKind.NearMissGroup))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.NotAGroup, nearMiss.Location, nearMiss.FullName));
        }

        var groups = new Dictionary<string, ClassInfo>(StringComparer.Ordinal);
        foreach (var namespaceGroups in classes.Where(static c => c.Kind == ClassKind.Group).GroupBy(static c => c.Namespace))
        {
            var ordered = namespaceGroups.ToArray();
            groups[namespaceGroups.Key] = ordered[0];
            foreach (var extra in ordered.Skip(1))
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.TooManyGroups, extra.Location, NamespaceLabel(extra.Namespace), ordered[0].FullName, extra.FullName));
            }
        }

        var endpoints = classes.Where(static c => c.Kind == ClassKind.Endpoint).ToArray();

        ReportDuplicateRoutes(context, groups, endpoints);

        context.AddSource("FastSharpAssemblyRegistry.g.cs", SourceText.From(BuildSource(groups, endpoints), Encoding.UTF8));
    }

    /// <summary>The group in <paramref name="namespace"/> itself or in the closest enclosing namespace.</summary>
    private static ClassInfo? FindGroup(IReadOnlyDictionary<string, ClassInfo> groups, string? @namespace)
    {
        while (@namespace is not null)
        {
            if (groups.TryGetValue(@namespace, out var group))
            {
                return group;
            }

            @namespace = ParentNamespace(@namespace);
        }

        return null;
    }

    private static string? ParentNamespace(string @namespace)
    {
        if (@namespace.Length == 0)
        {
            return null;
        }

        var dot = @namespace.LastIndexOf('.');
        return dot < 0 ? string.Empty : @namespace.Substring(0, dot);
    }

    private static ClassInfo? FindParentGroup(IReadOnlyDictionary<string, ClassInfo> groups, ClassInfo group) =>
        FindGroup(groups, ParentNamespace(group.Namespace));

    private static void ReportDuplicateRoutes(SourceProductionContext context, IReadOnlyDictionary<string, ClassInfo> groups, IEnumerable<ClassInfo> endpoints)
    {
        var seen = new Dictionary<string, ClassInfo>(StringComparer.Ordinal);
        foreach (var endpoint in endpoints)
        {
            var prefix = FullPrefix(groups, FindGroup(groups, endpoint.Namespace));
            if (prefix is null)
            {
                continue;
            }

            foreach (var route in endpoint.Routes)
            {
                var key = $"{route.Verb} {NormalizeRoute(prefix + "/" + route.Pattern)}";
                if (seen.TryGetValue(key, out var first))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateRoute, route.Location, key, first.FullName));
                }
                else
                {
                    seen[key] = endpoint;
                }
            }
        }
    }

    /// <summary>The joined prefixes of a group and its parents, or <see langword="null"/> when one is not a constant.</summary>
    private static string? FullPrefix(IReadOnlyDictionary<string, ClassInfo> groups, ClassInfo? group)
    {
        var parts = new List<string>();
        for (; group is not null; group = FindParentGroup(groups, group))
        {
            if (group.Prefix is null)
            {
                return null;
            }

            parts.Insert(0, group.Prefix);
        }

        return string.Join("/", parts);
    }

    /// <summary>Lower-cases the route, drops empty segments and treats every route parameter as the same.</summary>
    private static string NormalizeRoute(string route)
    {
        var segments = route
            .Split(['/'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static s => s.StartsWith("{", StringComparison.Ordinal) ? "{}" : s.ToLowerInvariant());
        return "/" + string.Join("/", segments);
    }

    private static string NamespaceLabel(string @namespace) => @namespace.Length == 0 ? "<global namespace>" : @namespace;

    private static string BuildSource(IReadOnlyDictionary<string, ClassInfo> groups, IEnumerable<ClassInfo> endpoints)
    {
        // Parents first, so every group's variable exists before its children use it.
        var orderedGroups = groups.Values
            .OrderBy(static g => g.Namespace.Length == 0 ? 0 : g.Namespace.Split('.').Length)
            .ThenBy(static g => g.FullName, StringComparer.Ordinal)
            .ToArray();
        var variables = new Dictionary<ClassInfo, string>();

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("[assembly: global::FastSharp.Modules.Registry.FastSharpRegistryAttribute(typeof(global::FastSharp.Modules.Generated.FastSharpAssemblyRegistry))]");
        sb.AppendLine();
        sb.AppendLine("namespace FastSharp.Modules.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Maps the endpoint groups and endpoints of this assembly. Generated by FastSharp.</summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"FastSharp.Generators\", null)]");
        // A file-local type: every assembly gets its own registry, and a project that references another one through
        // InternalsVisibleTo (a test project, for example) never sees a second type with the same name (CS0436).
        sb.AppendLine("file sealed class FastSharpAssemblyRegistry : global::FastSharp.Modules.Registry.IFastSharpAssemblyRegistry");
        sb.AppendLine("{");
        sb.AppendLine("    public void MapEndpoints(global::Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app)");
        sb.AppendLine("    {");

        foreach (var group in orderedGroups)
        {
            var variable = "group" + variables.Count;
            var parent = FindParentGroup(groups, group);
            sb.AppendLine($"        var {variable} = {group.FullName}.Map({(parent is null ? "app" : variables[parent])});");
            variables[group] = variable;
        }

        foreach (var endpoint in endpoints)
        {
            var group = FindGroup(groups, endpoint.Namespace);
            sb.AppendLine($"        {endpoint.FullName}.Map({(group is null ? "app" : variables[group])});");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private enum ClassKind
    {
        Endpoint,
        InvalidEndpoint,
        Group,
        NearMissGroup,
    }

    private sealed class RouteInfo(string verb, string pattern, Location location)
    {
        public string Verb { get; } = verb;

        public string Pattern { get; } = pattern;

        public Location Location { get; } = location;
    }

    private sealed class ClassInfo(
        ClassKind kind,
        string fullName,
        string @namespace,
        Location location,
        string? problem,
        string? prefix,
        ImmutableArray<RouteInfo> routes)
    {
        public ClassKind Kind { get; } = kind;

        public string FullName { get; } = fullName;

        public string Namespace { get; } = @namespace;

        public Location Location { get; } = location;

        public string? Problem { get; } = problem;

        public string? Prefix { get; } = prefix;

        public ImmutableArray<RouteInfo> Routes { get; } = routes;
    }
}
