using FastSharp.Modules;

namespace AotSmoke.Features.Greetings.GetGreeting;

public sealed class GetGreeting : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{name}", (string name, GreetingService greetings) => TypedResults.Ok(greetings.Greet(name)));
}
