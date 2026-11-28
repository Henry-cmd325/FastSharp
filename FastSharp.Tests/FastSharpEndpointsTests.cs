using FastSharp.Modules;
using FastSharp.Modules.Registry;
using FastSharp.Tests.Dtos;
using FastSharp.Tests.Endpoints;
using FastSharp.Tests.Modules;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Encodings.Web;
using Xunit;

namespace FastSharp.Tests;

public class FastSharpEndpointsTests
{
    private static async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<GreetingService>();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, RejectAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddFastSharpEndpoints(typeof(NoContextModule).Assembly);
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapFastSharpEndpoints();
        await app.StartAsync();
        return app;
    }

    [Fact]
    public void AddFastSharpEndpoints_RegistersModulesAndEndpoints()
    {
        var services = new ServiceCollection();
        services.AddFastSharpEndpoints(typeof(NoContextModule).Assembly);
        var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetService(typeof(GroupedModule)));
        Assert.NotNull(scope.ServiceProvider.GetService(typeof(PingEndpoint)));
    }

    [Fact]
    public void AddFastSharpEndpoints_RegistersModuleWithoutContext()
    {
        var services = new ServiceCollection();
        services.AddFastSharpEndpoints(typeof(NoContextModule).Assembly);
        var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetService(typeof(NoContextModule)));
        Assert.NotNull(scope.ServiceProvider.GetService(typeof(NoContextPingEndpoint)));
    }

    [Fact]
    public void FastSharpGenerator_RegistersAssemblyRegistry()
    {
        var found = FastSharpAssemblyRegistryStore.TryGetRegistry(typeof(NoContextModule).Assembly, out var registry);

        Assert.True(found);
        Assert.NotNull(registry);
        Assert.Contains(typeof(PingEndpoint), registry!.GetEndpointTypes(typeof(PingEndpoint).Namespace!));
    }

    [Fact]
    public void AddFastSharpEndpoints_ThrowsWhenAssemblyHasNoGeneratedRegistry()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddFastSharpEndpoints(typeof(string).Assembly));

        Assert.Contains("source-generated endpoint metadata", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MapFastSharpEndpoints_ThrowsWhenAssemblyHasNoGeneratedRegistry()
    {
        var builder = WebApplication.CreateBuilder();
        var app = builder.Build();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            app.MapFastSharpEndpoints(typeof(string).Assembly));

        Assert.Contains("source-generated endpoint metadata", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_UsesAssembliesRegisteredInAddFastSharpEndpoints()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/api/nocontext/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_ConfigureModule_PrefixesRoutes()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var groupedResponse = await client.GetAsync("/api/grouped/custom/ping");
        Assert.Equal(HttpStatusCode.OK, groupedResponse.StatusCode);
        Assert.Equal("pong", await groupedResponse.Content.ReadAsStringAsync());

        var ungroupedResponse = await client.GetAsync("/api/custom/ping");
        Assert.Equal(HttpStatusCode.NotFound, ungroupedResponse.StatusCode);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_ConfigureModule_AppliesConventionsToIncludedEndpoints()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/api/convention/custom/ping");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_ResolvesEndpointConstructorDependencies()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/api/injected/greetings/Ada");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Hello, Ada!", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MapFastSharpEndpoints_DefaultPrefix_MapsIncludedEndpoint()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var pingResponse = await client.GetAsync("/api/nocontext/ping");
        Assert.Equal(HttpStatusCode.OK, pingResponse.StatusCode);
        Assert.Equal("pong-no-context", await pingResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MapFastSharpEndpoints_WithValidation_ReturnsValidationProblemForInvalidRequest()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var invalidResponse = await client.PostAsJsonAsync("/api/validation", new ValidationRequest { Name = string.Empty });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        using var problem = await JsonDocument.ParseAsync(await invalidResponse.Content.ReadAsStreamAsync());
        Assert.True(problem.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty(nameof(ValidationRequest.Name), out _));

        var validResponse = await client.PostAsJsonAsync("/api/validation", new ValidationRequest { Name = "valid" });
        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);

        var body = await validResponse.Content.ReadFromJsonAsync<ValidationRequest>();
        Assert.NotNull(body);
        Assert.Equal("valid", body!.Name);
    }

    [Fact]
    public async Task MapFastSharpEndpoints_WithValidation_SkipsValidationWhenTheTargetArgumentIsMissing()
    {
        await using var app = await CreateAppAsync();
        var client = app.GetTestClient();

        var response = await client.PostAsync("/api/validation/missing-target", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("missing-target", await response.Content.ReadFromJsonAsync<string>());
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
