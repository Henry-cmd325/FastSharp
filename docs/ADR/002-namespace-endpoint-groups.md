# ADR 002: Namespace-based endpoint groups

## Status

Accepted (2026-11-30). Supersedes [ADR 001](001-registry-lifecycle.md).

## Context

After FastSharp became Native AOT first, its public API was `Module` (a base class with `ConfigureModule` and `Include<T>()`), `IEndpoint` with an instance `Map`, and `AddFastSharpEndpoints` / `MapFastSharpEndpoints`. It had these problems:

- **Two sources of truth.** The generator already found every endpoint, but each module also had to `Include<T>()` it. A forgotten `Include` left the endpoint unmapped, without a warning.
- **Constructor injection was a trap.** Endpoints were resolved once at startup, inside a scope that was disposed right away. A scoped service such as a `DbContext` taken in the constructor was already disposed when requests arrived.
- **Routes were split.** The module set `/api` and the endpoint set `/products`, so no single file owned the route.
- **A leaky surface.** `Module` had protected mutable fields and clashed with `System.Reflection.Module`.
- **Registry lookup by `ModuleInitializer`.** A module initializer runs only when code of its assembly runs, so a class library whose code had not run yet could be missing from the static store.

## Decision

- `IEndpoint` has a `static abstract void Map(IEndpointRouteBuilder app)`. Endpoints have no instance; dependencies are handler parameters.
- An endpoint group is a static class with `public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)`, found by that shape. No attribute, no interface.
- An endpoint maps into the closest group in its own or an enclosing namespace; groups nest the same way; with no group above, the endpoint maps at the root. One group per namespace.
- `Module`, `IFastModule`, `Include<T>()` and `AddFastSharpEndpoints` are removed. Nothing is registered in DI; apps call `AddProblemDetails()` themselves.
- `MapFastSharpEndpoints(params Assembly[])` stays; with no arguments it maps the entry assembly.
- The generator emits an internal registry per assembly and points to it with `[assembly: FastSharpRegistry(typeof(...))]`. The registry type is annotated for the trimmer, so the lookup works under Native AOT and for libraries whose code has not run.
- The generator reports FS001 (two groups in a namespace), FS002 (near-miss group), FS003 (duplicate route) and FS004 (endpoint that cannot be mapped).
- `FastSharp.Models` is retired: agents generate paging types per project.
- The package keeps the name `FastSharp.Modules`: areas and groups are still modules.

## Consequences

- Moving an endpoint to another namespace changes its group. This is visible in the file, unlike a folder convention, and FS003 catches the most dangerous result (two endpoints on one route).
- An endpoint cannot hold state. This is intended.
- This is a breaking change for every consumer; FastSharp is in beta.
