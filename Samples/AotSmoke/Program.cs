using System.Text.Json.Serialization;
using AotSmoke;
using FastSharp.Modules;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddSingleton<GreetingService>();
builder.Services.AddFastSharpEndpoints();

var app = builder.Build();
app.MapFastSharpEndpoints();
app.Run();

namespace AotSmoke
{
    [JsonSerializable(typeof(Greeting))]
    [JsonSerializable(typeof(GreetingRequest))]
    internal partial class AppJsonContext : JsonSerializerContext;
}
