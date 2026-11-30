using FastSharp.Modules.Core;

namespace AotSmoke;

public sealed record GreetingRequest(string Name);

public sealed record Greeting(string Message);

/// <summary>A service injected into an endpoint through its constructor.</summary>
public sealed class GreetingService
{
    public Greeting Greet(string name) => new($"Hello, {name}!");
}

/// <summary>Maps the greeting routes. The constructor dependency proves that DI can build endpoints after trimming.</summary>
public sealed class GreetingEndpoints(GreetingService greetings) : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/greetings/{name}", (string name) => TypedResults.Ok(greetings.Greet(name)));

        app.MapPost("/greetings", (GreetingRequest request) =>
            string.IsNullOrWhiteSpace(request.Name)
                ? Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = ["Name is required."] })
                : Results.Ok(greetings.Greet(request.Name)));
    }
}

public sealed class GreetingsModule : Module
{
    public GreetingsModule()
    {
        ConfigureModule("/api", group => group.WithTags("Greetings"));
        Include<GreetingEndpoints>();
    }
}

public sealed class HealthEndpoint : IEndpoint
{
    public void Map(RouteGroupBuilder app) => app.MapGet("/health", () => "ok");
}

public sealed class HealthModule : Module
{
    public HealthModule()
    {
        ConfigureModule("/", _ => { });
        Include<HealthEndpoint>();
    }
}
