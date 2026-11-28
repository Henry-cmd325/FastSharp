using FastSharp.Modules.Core;
using FastSharp.Tests.Endpoints;
using Microsoft.AspNetCore.Http;

namespace FastSharp.Tests.Modules;

public sealed class GroupedModule : Module
{
    public GroupedModule()
    {
        ConfigureModule("/api/grouped", conventions => conventions.WithTags("grouped"));
        Include<PingEndpoint>();
    }
}
