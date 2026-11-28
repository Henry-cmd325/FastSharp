using FastSharp.Modules.Core;
using FastSharp.Tests.Endpoints;

namespace FastSharp.Tests.Modules;

public sealed class InjectionModule : Module
{
    public InjectionModule()
    {
        ConfigureModule("/api/injected", _ => { });
        Include<GreetingEndpoint>();
    }
}
