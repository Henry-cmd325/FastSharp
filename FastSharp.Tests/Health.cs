using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests;

/// <summary>No group above this namespace, so the endpoint maps on the application itself.</summary>
public sealed class Health : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/health", () => "ok");
}
