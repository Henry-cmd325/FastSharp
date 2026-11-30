---
name: fastsharp
description: "Trigger: /fastsharp group, /fastsharp endpoint. Scaffold Native AOT safe FastSharp endpoint groups and endpoints, organized by namespace."
license: Apache-2.0
metadata:
  author: Henry-cmd325
  version: "3.0"
---
## Activation Contract

Use this skill when the user asks to scaffold or adjust FastSharp endpoint groups or endpoints. In FastSharp the namespace tree is the route tree: an endpoint maps into the closest endpoint group above its namespace. It is Native AOT first and does not generate CRUD, mappings or validators: write them explicitly.

## Hard Rules

- One `IEndpoint` per use case, in its own namespace: `<App>.Features.<Area>.<Slice>`. `Map` is `public static void Map(IEndpointRouteBuilder app)`.
- Endpoints have no constructor dependencies (they have no instance). Every service is a route handler parameter.
- An endpoint group is a static class `<Area>Group` in `<App>.Features.<Area>` with exactly `public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/prefix")...`. One group per namespace. Never call `MapGroup` in an endpoint to imitate a group.
- Use leading slashes in `MapGroup` prefixes and route templates. A slice's route is relative to its group (`"/"`, `"/{id:int}"`).
- Treat FastSharp diagnostics FS001–FS004 as bugs to fix, never suppress them.
- Business rules go in the domain classes as guards. Simple input checks go in the endpoint as plain code returning `Results.ValidationProblem(...)`. `Program.cs` calls `builder.Services.AddProblemDetails()`.
- Map DTOs explicitly (for example a static `From` method). Do not add reflection-based mappers.
- Every request and response type must be listed in the app's `JsonSerializerContext` (Native AOT has no reflection-based JSON).
- Every assembly containing FastSharp groups or endpoints must reference `FastSharp.Modules`, which delivers the source generator. Do not add a separate `FastSharp.Generators` reference. A class library with endpoints also sets `<EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>` for Native AOT.
- Preserve native Minimal API chaining for metadata, authorization, and filters.

## Decision Gates

| Request               | Scaffold                                                                                     |
| --------------------- | -------------------------------------------------------------------------------------------- |
| `/fastsharp group`    | `Features/<Area>/<Area>Group.cs` with the prefix and shared conventions of the area           |
| `/fastsharp endpoint` | `Features/<Area>/<Slice>/<Slice>.cs`: the `IEndpoint`, its request DTO and a static `Handle` |

## Execution Steps

1. Read [the reference](references/fastsharp-docs.md) before editing.
2. Identify the area, the route, request and response DTOs, input checks and domain rules.
3. Create the group if the area has none, then the slice. Do not register anything: the namespace places the endpoint.
4. Add new DTOs to the app's `JsonSerializerContext`.
5. Build and fix any FS diagnostic. For Native AOT apps, check with `dotnet publish -p:PublishAot=true` and by running the binary.

## Output Contract

Return the files changed, the final routes, assumptions made, and any follow-up required before running the app.
