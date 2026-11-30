namespace AotSmoke.Features;

/// <summary>Outer group: every endpoint under AotSmoke.Features is mapped below "/api".</summary>
public static class FeaturesGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/api");
}
