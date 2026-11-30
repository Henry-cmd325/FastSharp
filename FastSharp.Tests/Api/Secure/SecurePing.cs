using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Secure;

public sealed class SecurePing : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/ping", () => "pong-secure");
}
