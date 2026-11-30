using System.Reflection;
using FastSharp.Modules.Logging;
using FastSharp.Modules.Registry;
using Microsoft.Extensions.Logging.Abstractions;

namespace FastSharp.Modules;

/// <summary>Extension methods that map FastSharp endpoints.</summary>
public static class EndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps every endpoint group and endpoint that the FastSharp source generator found in the given assemblies.
    /// </summary>
    /// <param name="app">The application's endpoint route builder.</param>
    /// <param name="assemblies">
    /// The assemblies to map. With none, FastSharp maps the application's entry assembly (the project with
    /// <c>Program.cs</c>). When endpoints also live in class libraries, list every assembly, including the entry assembly.
    /// </param>
    /// <returns>The same <paramref name="app"/>, for chaining.</returns>
    /// <exception cref="InvalidOperationException">An assembly was not compiled with the FastSharp source generator.</exception>
    public static IEndpointRouteBuilder MapFastSharpEndpoints(this IEndpointRouteBuilder app, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            // Assembly.GetCallingAssembly() throws under Native AOT, so the default is the entry assembly.
            assemblies = [Assembly.GetEntryAssembly()
                ?? throw new InvalidOperationException("FastSharp could not find the entry assembly. Pass the assemblies that contain your endpoints, for example MapFastSharpEndpoints(typeof(Program).Assembly).")];
        }

        var logger = app.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger(FastSharpLogger.CategoryName)
            ?? NullLogger.Instance;

        foreach (var assembly in assemblies.Distinct())
        {
            var assemblyName = assembly.GetName().Name ?? assembly.FullName ?? "unknown";
            FastSharpLogger.LogMappingAssembly(logger, assemblyName);
            FastSharpRegistry.GetRequired(assembly).MapEndpoints(app);
        }

        return app;
    }
}
