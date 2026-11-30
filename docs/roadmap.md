# Roadmap

[Back to README](../README.md)

## Index

- [Modular architecture](architecture.md)

# FastSharp 1.0 Minimum Viable Product (MVP)

- [x] Structured logging for module mapping
- [x] Native AOT: source-generated discovery, `IsAotCompatible` library, AOT smoke test in CI
- [x] Basic `dotnet new` API template (`fastsharp-api`)
- [ ] Filtering (optional)

# 🚀 FastSharp Framework Roadmap

FastSharp is a lightweight, Native AOT first .NET 10 library that maps Minimal API endpoints by namespace at compile time. Generated CRUD, Mapster mapping and the FluentValidation integration were removed: AI agents write explicit endpoints and mappings, and business rules live in the domain.

---

## 🏗️ Phase 1: Modular Core

*Goal: Endpoints as independent slices, grouped by namespace into plain `MapGroup` groups.*

- [x] `IEndpoint` discovery and mapping
- [x] Namespace-based endpoint groups (replace `Module` and `Include<T>()`)
- [x] Build-time diagnostics FS001–FS004 (group per namespace, group signature, duplicate routes, unmappable endpoints)
- [x] Native AOT safe registration (generic, source-generated; no runtime scanning)
- [ ] Native AOT `fastsharp-api` template (pending a data access choice; EF Core AOT is experimental)
- [ ] Per-area dependency registration for reusable endpoint packages

## 🛠️ Phase 2: DX Refinement

*Goal: Improve diagnostics, conventions, and consumer guidance.*

- [ ] **Internal Scoping Pattern**:
  - Standardize the use of `internal` modifiers for services to prevent cross-module leakage.
  - Document the "Public API / Internal Implementation" pattern for module creators.
- [ ] **Fluent Endpoint Mapping**:
  - Generate a route map file (every group and endpoint) for review.
- [ ] **Error Messaging &amp; Diagnostics**:
  - Implement clear startup diagnostics to alert developers if a service an endpoint needs is missing.

## 🖥️ Phase 3: GenUIModule (Automated Admin Panel)

*Goal: Provide immediate visual value by generating a Blazor-based backoffice from API metadata.*

- [ ] **Metadata Extraction Engine**:
  - Read `IEndpoint` definitions and their DTOs/Records from source-generated metadata (no runtime reflection, to stay AOT-safe).
- [ ] **Dynamic Blazor Components**:
  - Develop generic UI components (DataGrids, Auto-Forms) that adapt to the discovered metadata.
- [ ] **Zero-Code Admin Dashboard**:
  - Launch `/admin` dashboard that automatically builds CRUD interfaces for any registered module.
  - Surface validation problems returned by endpoints as real-time feedback in generated forms.

## 📦 Phase 4: Packaging &amp; Ecosystem

*Goal: Prepare FastSharp for distribution and community adoption.*

- [ ] **NuGet Modularization**:
- [ ] **Clean Architecture sample**: Add a reference sample that places FastSharp in the API layer (issue #30).
- [ ] **Clean Architecture template**: Add `dotnet new fastsharp-clean` after the sample is complete (issue #31; blocked by #30).
- [ ] **Real-world sample**: Build a reference implementation beyond the basic template.

---

> **Vision**: To make .NET development as agile as modern frontend frameworks, without sacrificing the robustness of the C# ecosystem.
