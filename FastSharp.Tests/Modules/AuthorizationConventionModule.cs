using FastSharp.Modules.Core;
using FastSharp.Tests.Endpoints;
using Microsoft.AspNetCore.Builder;

namespace FastSharp.Tests.Modules;

public sealed class AuthorizationConventionModule : Module
{
    public AuthorizationConventionModule()
    {
        ConfigureModule("/api/convention", conventions => conventions.RequireAuthorization());
        Include<PingEndpoint>();
    }
}
