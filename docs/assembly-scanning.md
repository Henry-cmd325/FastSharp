# Mapping more than one assembly

[Back to README](../README.md)

## Index

- [Architecture](architecture.md)
- [Customization](customization.md)

FastSharp does not scan assemblies with reflection. The FastSharp source generator runs in every project that references `FastSharp.Modules` and writes, for that project, the code that maps its endpoint groups and endpoints. `MapFastSharpEndpoints` runs that code for the assemblies you choose. This is why FastSharp works with trimming and Native AOT.

With no arguments, `MapFastSharpEndpoints()` maps the app's own assembly (the project that contains `Program.cs`). FastSharp finds it through `IHostEnvironment.ApplicationName`, so this also works in HTTP tests with `WebApplicationFactory<Program>`, where the entry assembly is the test host.

The generated code is private to each assembly. A test project that references the API project, even with `InternalsVisibleTo`, needs no extra setup.

If endpoints also live in class libraries, list every assembly to map, including the app's own:

```csharp
app.MapFastSharpEndpoints(
    typeof(Program).Assembly,
    typeof(BillingGroup).Assembly);
```

Each assembly keeps its own namespace tree: a group in one assembly never contains endpoints from another.

For Native AOT, a class library with endpoints also needs the Request Delegate Generator, which only web projects turn on by default:

```xml
<EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>
```

An assembly that was not compiled with the FastSharp source generator (one that does not reference `FastSharp.Modules`) throws an `InvalidOperationException`.
