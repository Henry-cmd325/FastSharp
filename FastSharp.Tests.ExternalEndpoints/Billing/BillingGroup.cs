using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.ExternalEndpoints.Billing;

public static class BillingGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/billing");
}
