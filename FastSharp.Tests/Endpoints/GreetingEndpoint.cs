using FastSharp.Modules.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Endpoints;

public sealed class GreetingService
{
    public string Greet(string name) => $"Hello, {name}!";
}

/// <summary>An endpoint with a constructor dependency, resolved from DI when the module is mapped.</summary>
public sealed class GreetingEndpoint(GreetingService greetings) : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/greetings/{name}", (string name) => greetings.Greet(name));
    }
}
