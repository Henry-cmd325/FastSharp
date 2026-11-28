# Modular architecture

[Back to README](../README.md)

## Index

- [Design philosophy](#design-philosophy)
- [What is a module?](#what-is-a-module)
- [Differences from traditional Controllers](#differences-from-traditional-controllers)
- [Relationship with Vertical Slice Architecture](#relationship-with-vertical-slice-architecture)
- [Example: a module with several endpoints](#example-a-module-with-several-endpoints)
- [Native AOT](#native-aot)

---

## Design philosophy

FastSharp does not organize the backend around traditional technical layers (Controllers, Services, Repositories), but around **domain modules**.

> 🧠 If you are looking for practical project structure guidance, see [How to FastSharp](how-to-fastsharp.md).

Its main perspective is:

- **Modules** define the route group and the conventions its endpoints share
- **Endpoints** implement behavior as independent classes, one per use case

Each module represents a functional capability of the system and acts as a composition and configuration unit.

The goal is:
- Reduce friction when creating APIs
- Keep high cohesion by domain
- Make project and team scalability easier
- Run anywhere, including as a Native AOT binary

---

## What is a module?

A module represents a specific domain or feature of the system. It groups the **endpoints** of that feature under a single route group.

A module is responsible for:
- Defining the route group and the module contract
- Registering endpoints (with `Include<T>()`)
- Configuring HTTP metadata and conventions (tags, descriptions, authorization, filters)
- Acting as a domain boundary

A module **should not**:
- Contain business logic
- Implement queries directly
- Access or couple to other modules

---

## Differences from traditional Controllers

A `Module` is **not** a traditional MVC controller.

Main differences:
- It does not inherit from `ControllerBase`
- It does not handle requests directly
- It does not define HTTP actions
- Its responsibility is **composing and configuring endpoints**
- Actual request behavior is implemented by `IEndpoint` classes

This avoids oversized controllers and promotes a domain-based organization.

---

## Relationship with Vertical Slice Architecture

FastSharp is inspired by **Vertical Slice Architecture**. Each `IEndpoint` is one slice: one use case with its request, its handler and its response. The module groups the related slices of one domain and gives them a shared route group.

---

## Example: a module with several endpoints

```csharp
// YourProject/Modules/Inventory/InventoryModule.cs
using FastSharp.Modules.Core;

public class InventoryModule : Module
{
    public InventoryModule()
    {
        ConfigureModule("/api/inventory", module => module
            .WithTags("Inventory")
            .WithDescription("Inventory domain endpoints"));

        Include<ListProducts>();
        Include<GetProduct>();
        Include<ReceiveStock>();
        Include<CheckStock>();
    }
}
```

In this example:

- the module contract is the `/api/inventory` route group
- each use case is an explicit `IEndpoint` implementation

Endpoints are mapped on the module route group. For example, if `CheckStock` maps `"/products/{id}/stock"`, the final route becomes `/api/inventory/products/{id}/stock`.

`ConfigureModule(...)` configures that module group through `IEndpointConventionBuilder`, so it is the place for module-wide metadata and policies. `IEndpoint.Map(RouteGroupBuilder app)` implementations receive the route group to map their concrete routes.

## Visual representation

```mermaid
graph TD
    subgraph "Inventory Module"
        D[Module Configuration] -->|Configures| G[Route Group '/api/inventory']

        subgraph "Endpoints"
            E1[ListProducts]
            E2[GetProduct]
            E3[ReceiveStock]
            E4[CheckStock]
        end

        G --> E1
        G --> E2
        G --> E3
        G --> E4
    end
```

---

## Native AOT

FastSharp is designed for Native AOT:

- A source generator lists your modules and endpoints at compile time; there is no reflection scanning at runtime.
- Modules and endpoints are registered with generic calls (`AddTransient<T>()`), so the trimmer keeps their constructors.
- `FastSharp.Modules` is built with `IsAotCompatible=true` and fails on any trim or AOT warning.
- CI publishes a sample app with `PublishAot=true`, runs the binary, and calls its endpoints (`eng/aot-smoke.sh`).

Your app still needs a `JsonSerializerContext` that lists its request and response types, because Native AOT has no reflection-based JSON.
