using Microsoft.CodeAnalysis;

namespace FastSharp.Generators;

/// <summary>The diagnostics that keep FastSharp's namespace conventions from drifting silently.</summary>
internal static class Diagnostics
{
    private const string Category = "FastSharp";

    public static readonly DiagnosticDescriptor TooManyGroups = new(
        id: "FS001",
        title: "Only one endpoint group per namespace",
        messageFormat: "Namespace '{0}' already has the endpoint group '{1}', so '{2}' cannot be one too. Move it to its own namespace.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NotAGroup = new(
        id: "FS002",
        title: "Class looks like an endpoint group but is not one",
        messageFormat: "'{0}' looks like an endpoint group, but it has no 'public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)' method, or the class is not visible to its assembly. FastSharp ignores it.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DuplicateRoute = new(
        id: "FS003",
        title: "Two endpoints map the same route",
        messageFormat: "The route '{0}' is already mapped by '{1}'",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor EndpointCannotBeMapped = new(
        id: "FS004",
        title: "Endpoint cannot be mapped",
        messageFormat: "'{0}' implements IEndpoint, but FastSharp cannot map it because {1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
