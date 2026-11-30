using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api;

/// <summary>The outer group: every endpoint under FastSharp.Tests.Api is mapped below "/api".</summary>
public static class ApiGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/api");
}
