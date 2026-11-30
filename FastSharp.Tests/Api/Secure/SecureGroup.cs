using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Secure;

/// <summary>A group whose conventions (here, authorization) apply to every endpoint in it.</summary>
public static class SecureGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/secure").RequireAuthorization();
}
