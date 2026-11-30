using FastSharp.Modules;
using FastSharp.Tests.Api.Greetings;
using FastSharp.Tests.ExternalEndpoints.Billing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Reflection;
using System.Text.Encodings.Web;
using Xunit;

namespace FastSharp.Tests;

public class FastSharpEndpointsTests
{
    private static readonly Assembly TestAssembly = typeof(FastSharpEndpointsTests).Assembly;

    private static async Task<WebApplication> CreateAppAsync(params Assembly[] assemblies)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<GreetingService>();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, RejectAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapFastSharpEndpoints(assemblies.Length == 0 ? [TestAssembly] : assemblies);
        await app.StartAsync();
        return app;
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(WebApplication app, string path)
    {
        var response = await app.GetTestClient().GetAsync(path);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EndpointWithoutGroup_MapsAtTheRoot()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal((HttpStatusCode.OK, "ok"), await GetAsync(app, "/health"));
    }

    [Fact]
    public async Task EndpointInGroupNamespace_MapsIntoNestedGroups()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal((HttpStatusCode.OK, "pong-products"), await GetAsync(app, "/api/products/ping"));
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(app, "/products/ping")).Status);
    }

    [Fact]
    public async Task EndpointInSliceNamespace_MapsIntoTheClosestGroupAbove()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal((HttpStatusCode.OK, "product-7"), await GetAsync(app, "/api/products/7"));
    }

    [Fact]
    public async Task EndpointInNamespaceWithoutGroup_UsesTheEnclosingGroup()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal((HttpStatusCode.OK, "Hello, Ada!"), await GetAsync(app, "/api/greetings/Ada"));
    }

    [Fact]
    public async Task GroupConventions_ApplyToItsEndpoints()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(app, "/api/secure/ping")).Status);
    }

    [Fact]
    public async Task GroupConventions_DoNotLeakToSiblingGroups()
    {
        await using var app = await CreateAppAsync();

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(app, "/api/products/ping")).Status);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_MapsOnlyTheGivenAssemblies()
    {
        await using var app = await CreateAppAsync(TestAssembly);

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(app, "/billing/invoices")).Status);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_MapsEndpointsFromSeveralAssemblies()
    {
        // The library's code has not run before this call, so this also proves the lookup does not depend on it.
        await using var app = await CreateAppAsync(TestAssembly, typeof(BillingGroup).Assembly);

        Assert.Equal((HttpStatusCode.OK, "invoices"), await GetAsync(app, "/billing/invoices"));
        Assert.Equal((HttpStatusCode.OK, "ok"), await GetAsync(app, "/health"));
    }

    [Fact]
    public async Task MapFastSharpEndpoints_IgnoresRepeatedAssemblies()
    {
        await using var app = await CreateAppAsync(TestAssembly, TestAssembly);

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(app, "/health")).Status);
    }

    [Fact]
    public void MapFastSharpEndpoints_ThrowsWhenAssemblyHasNoGeneratedRegistry()
    {
        var app = WebApplication.CreateBuilder().Build();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            app.MapFastSharpEndpoints(typeof(string).Assembly));

        Assert.Contains("source-generated endpoint metadata", exception.Message, StringComparison.Ordinal);
    }

    private sealed class RejectAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
    }
}
