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
    /// The assemblies to map. With none, FastSharp maps the application's assembly (the project with <c>Program.cs</c>):
    /// the assembly named by <see cref="IHostEnvironment.ApplicationName"/>, or else the entry assembly. This also works
    /// under <c>WebApplicationFactory</c>, where the entry assembly is the test host. When endpoints also live in class
    /// libraries, list every assembly, including the application's.
    /// </param>
    /// <returns>The same <paramref name="app"/>, for chaining.</returns>
    /// <exception cref="InvalidOperationException">An assembly was not compiled with the FastSharp source generator.</exception>
    public static IEndpointRouteBuilder MapFastSharpEndpoints(this IEndpointRouteBuilder app, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            assemblies = [FindApplicationAssembly(app.ServiceProvider)];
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

    private static Assembly FindApplicationAssembly(IServiceProvider services)
    {
        // The host sets ApplicationName to the assembly with Program.cs. Under WebApplicationFactory the entry assembly
        // is the test host, but ApplicationName still names the application, so it comes first.
        // Assembly.GetCallingAssembly() is not an option: it throws under Native AOT.
        var applicationName = services.GetService<IHostEnvironment>()?.ApplicationName;
        if (!string.IsNullOrEmpty(applicationName))
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(assembly.GetName().Name, applicationName, StringComparison.Ordinal))
                {
                    return assembly;
                }
            }
        }

        return Assembly.GetEntryAssembly()
            ?? throw new InvalidOperationException("FastSharp could not find the application assembly. Pass the assemblies that contain your endpoints, for example MapFastSharpEndpoints(typeof(Program).Assembly).");
    }
}
