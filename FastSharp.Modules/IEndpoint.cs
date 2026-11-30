namespace FastSharp.Modules;

/// <summary>
/// An endpoint: one use case of the API. FastSharp finds every implementation at compile time and maps it.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Map(IEndpointRouteBuilder)"/> is static, so an endpoint has no instance and no constructor.
/// Take dependencies as parameters of the route handler; ASP.NET Core resolves them for each request.
/// </para>
/// <para>
/// The endpoint is mapped inside the closest endpoint group whose namespace contains the endpoint's
/// namespace, or on the application itself when there is none. An endpoint group is a static class with
/// <c>public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)</c>.
/// </para>
/// </remarks>
public interface IEndpoint
{
    /// <summary>Maps the endpoint's routes.</summary>
    /// <param name="app">The endpoint group this endpoint belongs to, or the application when it has no group.</param>
    static abstract void Map(IEndpointRouteBuilder app);
}
