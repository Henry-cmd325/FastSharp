using FastSharp.Modules.Logging;
using FastSharp.Modules.Registry;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;

namespace FastSharp.Modules;

/// <summary>Extension methods for registering and mapping FastSharp endpoints in an ASP.NET Core application.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers FastSharp modules and endpoints from the given assemblies.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="assemblies">The assemblies to use. Defaults to the application's entry assembly when none are provided.</param>
    public static IServiceCollection AddFastSharpEndpoints(this IServiceCollection services, params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
        {
            assemblies = [GetEntryAssembly()];
        }

        // Endpoints answer bad input with Results.ValidationProblem. AddProblemDetails registers the
        // framework's source-generated JSON metadata for ProblemDetails, so those responses also
        // serialize under Native AOT, where the app's JsonSerializerContext is the only resolver.
        services.AddProblemDetails();

        var registeredAssemblies = assemblies.Distinct().ToArray();
        services.AddSingleton(new FastSharpAssemblyRegistration(registeredAssemblies));

        foreach (var assembly in registeredAssemblies)
        {
            var registry = FastSharpAssemblyRegistryStore.GetRequiredRegistry(assembly);
            registry.RegisterServices(services);

        }

        return services;
    }

    /// <summary>
    /// Maps all FastSharp modules and endpoints from the assemblies registered via <see cref="AddFastSharpEndpoints(IServiceCollection, Assembly[])"/>.
    /// Call this in your application's middleware pipeline after <c>app.Build()</c>.
    /// </summary>
    /// <param name="app">The application's endpoint route builder.</param>
    public static void MapFastSharpEndpoints(this IEndpointRouteBuilder app)
    {
        var registration = app.ServiceProvider.GetService<FastSharpAssemblyRegistration>();
        var assemblies = registration?.Assemblies.ToArray() ?? [GetEntryAssembly()];
        MapFastSharpEndpoints(app, assemblies);
    }

    /// <summary>
    /// Maps all FastSharp modules and endpoints from the specified assemblies.
    /// Use this overload when you did not call <see cref="AddFastSharpEndpoints(IServiceCollection, Assembly[])"/> with assembly arguments.
    /// </summary>
    /// <param name="app">The application's endpoint route builder.</param>
    /// <param name="assemblies">The assemblies whose modules and endpoints should be mapped.</param>
    public static void MapFastSharpEndpoints(this IEndpointRouteBuilder app, params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
        {
            assemblies = [GetEntryAssembly()];
        }

        var distinctAssemblies = assemblies.Distinct().ToArray();
        var logger = app.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger(FastSharpLogger.CategoryName)
            ?? NullLogger.Instance;

        FastSharpLogger.LogStartingModuleScan(logger, distinctAssemblies.Length);

        foreach (var assembly in distinctAssemblies)
        {
            var assemblyName = assembly.GetName().Name ?? assembly.FullName ?? "unknown";
            FastSharpLogger.LogScanningAssembly(logger, assemblyName);

            var registry = FastSharpAssemblyRegistryStore.GetRequiredRegistry(assembly);
            registry.MapEndpoints(app);
        }

        FastSharpLogger.LogCompletedModuleScan(logger);
    }

    // Assembly.GetCallingAssembly() throws PlatformNotSupportedException under Native AOT,
    // so the default is the entry assembly (the app that holds Program).
    private static Assembly GetEntryAssembly()
    {
        return Assembly.GetEntryAssembly()
            ?? throw new InvalidOperationException("FastSharp could not find the entry assembly. Pass the assemblies that contain your modules, for example AddFastSharpEndpoints(typeof(Program).Assembly).");
    }
}
