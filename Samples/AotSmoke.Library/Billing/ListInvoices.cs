using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AotSmoke.Library.Billing;

public sealed class ListInvoices : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/invoices", () => "invoices");
}
