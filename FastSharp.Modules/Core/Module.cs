using FastSharp.Modules.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FastSharp.Modules.Core;

/// <summary>
/// Base class for a FastSharp module. Defines a route group and composes <see cref="IEndpoint"/> implementations.
/// </summary>
public abstract class Module : IFastModule
{
    // Each included endpoint is resolved through a generic call, so Native AOT keeps its constructor.
    private readonly List<(string Name, Func<IServiceProvider, IEndpoint> Resolve)> _moduleEndpoints = [];
    /// <summary>Optional configuration action applied to the module's <see cref="RouteGroupBuilder"/> at map time.</summary>
    protected Action<RouteGroupBuilder>? _groupConfiguration;
    /// <summary>The URL prefix for this module's route group. Defaults to <c>"/api"</c>.</summary>
    protected string urlPrefix = "/api";

    // This is implemented explicitly so the method cannot be called directly by consumers,
    // and can only be invoked by the FastSharp engine when building the Minimal APIs.
    void IFastModule.Map(IEndpointRouteBuilder app)
    {
        MapEndpoints(app);
    }

    internal void MapEndpoints(IEndpointRouteBuilder app)
    {
        var logger = app.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger(FastSharpLogger.CategoryName)
            ?? NullLogger.Instance;

        FastSharpLogger.LogMappingModule(logger, GetType().Name, urlPrefix);

        var group = app.MapGroup(urlPrefix);
        _groupConfiguration?.Invoke(group);
        using var scope = app.ServiceProvider.CreateScope();
        var provider = scope.ServiceProvider;
        foreach (var (name, resolve) in _moduleEndpoints)
        {
            FastSharpLogger.LogMappingCustomEndpoint(logger, name, urlPrefix);
            resolve(provider).Map(group);
        }
    }

    /// <summary>
    /// Configures the routing module with a specified URL prefix and shared endpoint conventions for the route group.
    /// </summary>
    /// <param name="prefix">The URL prefix to apply to the route group (use a leading slash, e.g. <c>"/api"</c>). This prefix is the base path for all routes defined within the module.</param>
    /// <param name="configure">An action that configures shared endpoint conventions for the route group, such as metadata,
    /// authorization policies, filters, and OpenAPI settings. Define custom routes in <see cref="IEndpoint.Map(RouteGroupBuilder)"/>.</param>
    protected void ConfigureModule(string prefix, Action<IEndpointConventionBuilder> configure)
    {
        urlPrefix = prefix;
        _groupConfiguration = group => configure(group);
    }

    /// <summary>
    /// Adds the specified endpoint to the module's collection of recognized endpoints.
    /// </summary>
    /// <remarks>
    /// Call this method to register an additional endpoint with the module.
    /// </remarks>
    /// <typeparam name="TEndpoint">The type of the endpoint to include. Must implement the IEndpoint interface.</typeparam>
    protected void Include<TEndpoint>() where TEndpoint : IEndpoint
    {
        _moduleEndpoints.Add((typeof(TEndpoint).Name, static provider => provider.GetRequiredService<TEndpoint>()));
    }
}
