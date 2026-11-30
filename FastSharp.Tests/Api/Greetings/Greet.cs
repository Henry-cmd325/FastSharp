using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Greetings;

public sealed class GreetingService
{
    public string Greet(string name) => $"Hello, {name}!";
}

/// <summary>
/// No group in FastSharp.Tests.Api.Greetings, so this maps into <see cref="ApiGroup"/>.
/// The service is a handler parameter, resolved for each request.
/// </summary>
public sealed class Greet : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/greetings/{name}", (string name, GreetingService greetings) => greetings.Greet(name));
}
