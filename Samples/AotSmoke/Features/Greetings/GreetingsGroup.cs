namespace AotSmoke.Features.Greetings;

public sealed record GreetingRequest(string Name);

public sealed record Greeting(string Message);

/// <summary>A service that endpoints take as a handler parameter, resolved for each request.</summary>
public sealed class GreetingService
{
    public Greeting Greet(string name) => new($"Hello, {name}!");
}

/// <summary>Nested group, mapped inside <see cref="FeaturesGroup"/>.</summary>
public static class GreetingsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/greetings").WithTags("Greetings");
}
