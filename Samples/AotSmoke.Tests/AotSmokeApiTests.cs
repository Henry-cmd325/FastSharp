using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AotSmoke.Tests;

/// <summary>Calls the AotSmoke app in memory, through <see cref="WebApplicationFactory{TEntryPoint}"/>.</summary>
public sealed class AotSmokeApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task MapFastSharpEndpointsWithoutArguments_MapsTheApiNotTheTestHost()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EndpointInGroup_IsMapped()
    {
        var response = await factory.CreateClient().GetAsync("/api/greetings/Ada");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Hello, Ada!", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EndpointFromSecondAssembly_IsMapped()
    {
        var response = await factory.CreateClient().GetAsync("/billing/invoices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task InvalidBody_ReturnsValidationProblem()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/greetings", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
