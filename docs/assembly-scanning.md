# Assembly scanning

[Back to README](../README.md)

## Index

- [Modular architecture](architecture.md)
- [Customization](customization.md)

FastSharp does not scan assemblies with reflection. The FastSharp source generator runs in every project that references `FastSharp.Modules` and emits a registry that lists the project's concrete modules (`IFastModule`) and endpoints (`IEndpoint`). At startup, `AddFastSharpEndpoints` and `MapFastSharpEndpoints` use the registries of the assemblies you choose. This is why FastSharp works with trimming and Native AOT.

With no arguments, both methods use the app's entry assembly (the project that contains `Program.cs`).

If your modules live in a different assembly, pass it explicitly:

```csharp
var assemblies = new[] { typeof(ProductsModule).Assembly };

builder.Services.AddFastSharpEndpoints(assemblies);
app.MapFastSharpEndpoints(assemblies);
```

`MapFastSharpEndpoints()` without arguments reuses the assemblies passed to `AddFastSharpEndpoints`.

An assembly without a generated registry (one that does not reference `FastSharp.Modules`) throws an `InvalidOperationException`.
