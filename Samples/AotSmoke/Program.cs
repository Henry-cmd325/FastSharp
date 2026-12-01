using System.Text.Json.Serialization;
using AotSmoke;
using AotSmoke.Features.Greetings;
using AotSmoke.Library.Billing;
using FastSharp.Modules;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<GreetingService>();

var app = builder.Build();
app.MapFastSharpEndpoints();                               // the application assembly (this project)
app.MapFastSharpEndpoints(typeof(BillingGroup).Assembly);  // a class library with its own endpoints
app.Run();

namespace AotSmoke
{
    [JsonSerializable(typeof(Greeting))]
    [JsonSerializable(typeof(GreetingRequest))]
    internal partial class AppJsonContext : JsonSerializerContext;
}
