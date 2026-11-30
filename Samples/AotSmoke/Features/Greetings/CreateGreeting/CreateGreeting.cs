using FastSharp.Modules;

namespace AotSmoke.Features.Greetings.CreateGreeting;

public sealed class CreateGreeting : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/", (GreetingRequest request, GreetingService greetings) =>
            string.IsNullOrWhiteSpace(request.Name)
                ? Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = ["Name is required."] })
                : Results.Ok(greetings.Greet(request.Name)));
}
