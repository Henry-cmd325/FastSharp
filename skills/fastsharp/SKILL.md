---
name: fastsharp
description: "Trigger: /fastsharp module, /fastsharp endpoint. Scaffold Native AOT safe FastSharp modules and endpoints using project conventions."
license: Apache-2.0
metadata:
  author: Henry-cmd325
  version: "2.0"
---
## Activation Contract

Use this skill when the user asks to scaffold or adjust FastSharp modules or endpoints. FastSharp is modules plus endpoints, Native AOT first. It does not generate CRUD, mappings or validators: write them explicitly.

## Hard Rules

- Use leading slashes for owned route prefixes in `ConfigureModule` and Minimal API route templates.
- One `IEndpoint` per use case; add it to its module with `Include<TEndpoint>()`.
- Business rules go in the domain classes as guards. Simple input checks go in the endpoint as plain code returning `Results.ValidationProblem(...)`.
- Map DTOs explicitly (for example a static `From` method). Do not add reflection-based mappers.
- Every request and response type must be listed in the app's `JsonSerializerContext` (Native AOT has no reflection-based JSON).
- Every assembly containing FastSharp modules or endpoints must reference `FastSharp.Modules`, which delivers the source generator that emits its `IFastSharpAssemblyRegistry`. Do not add a separate `FastSharp.Generators` reference.
- Preserve native Minimal API chaining for metadata, authorization, and filters.

## Decision Gates

| Request               | Scaffold                                                                    |
| --------------------- | --------------------------------------------------------------------------- |
| `/fastsharp module`   | A domain module with `ConfigureModule` and `Include<TEndpoint>()` calls      |
| `/fastsharp endpoint` | An `IEndpoint` implementation mapped on the module route group, plus its DTOs |

## Execution Steps

1. Read the relevant local references before editing.
2. Identify the domain, route prefix, request and response DTOs, input checks and domain rules.
3. Scaffold the smallest useful files and update module registration.
4. Add new DTOs to the app's `JsonSerializerContext`.
5. Verify route prefixes, assembly registration, and English comments/docs. For Native AOT apps, check with `dotnet publish -p:PublishAot=true` and by running the binary.

## Output Contract

Return the files changed, the final routes, assumptions made, and any follow-up required before running the app.

## References

- `skills/fastsharp/references/fastsharp-docs.md`
