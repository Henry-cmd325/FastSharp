using FastSharp.Modules;

namespace AotSmoke;

/// <summary>No group above this namespace, so the endpoint maps on the application itself.</summary>
public sealed class Health : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/health", () => "ok");
}
