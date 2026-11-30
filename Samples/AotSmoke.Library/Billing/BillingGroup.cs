using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AotSmoke.Library.Billing;

public static class BillingGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/billing");
}
