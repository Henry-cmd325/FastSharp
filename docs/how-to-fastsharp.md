# 🧠 How to FastSharp

This guide shows the recommended ways to structure a FastSharp project.

In FastSharp, **the namespace tree is the route tree**. An endpoint is mapped inside the closest endpoint group above its namespace, so the layout below is not only a convention: it decides your routes. See [Architecture](architecture.md) for the exact rules.

FastSharp supports a progression:

1. **Single Project** for simple apps and MVPs
2. **Clean Architecture project** for growing applications
3. **Several assemblies** when areas need stronger separation or reuse

If you are just getting started, begin simple and only add complexity when your project actually needs it.

---

## Start with the basic template

Install the published template pack and create a new FastSharp API:

```bash
dotnet new install FastSharp.Templates
dotnet new fastsharp-api -n MyApi --Database InMemory --EnableSwagger true
cd MyApi
dotnet run
```

The template shows a products area: a `ProductsGroup` and one slice per use case, backed by EF Core, with a domain guard, simple input checks and optional Swagger UI. `--Database` accepts `InMemory`, `SqlServer`, `Postgres`, or `MySql`; `--EnableSwagger` defaults to `true`.

The template is a starting point, not a required architecture. FastSharp itself does not depend on EF Core: each endpoint uses whatever data access you choose.

> **Native AOT:** the template targets the regular JIT runtime because EF Core's Native AOT support is still experimental. For a Native AOT app, see the Quick Start in the [README](../README.md) and `Samples/AotSmoke`.

---

## 🟢 1. Single Project (MVP / Simple apps)

```text
MyApi/
├── Features/
│   ├── FeaturesGroup.cs          // "/api" (optional)
│   └── Products/
│       ├── ProductsGroup.cs      // "/products"
│       ├── CreateProduct/
│       │   └── CreateProduct.cs  // POST /api/products
│       ├── GetProduct/
│       │   └── GetProduct.cs     // GET /api/products/{id}
│       └── Shared/
│           └── ProductDto.cs
├── Data/
│   └── ApiDbContext.cs
├── Health.cs                     // GET /health (no group above it)
└── Program.cs
```

**Use this when:** building prototypes or small applications, or learning FastSharp.

---

## 🟡 2. Clean Architecture project

Keep the endpoints in the API project and move the domain and data access to their own projects. The `Features/` layout of the API project does not change.

```text
Solution/
├── MyApp.Api/            // Program.cs + Features/<Area>/<Slice>/
├── MyApp.Domain/         // entities and their guards
└── MyApp.Infrastructure/ // data access
```

**Use this when:** your application is growing and you want the domain free of web concerns.

---

## 🔵 3. Several assemblies (Advanced)

An area can live in its own class library, with its own groups and endpoints. List every assembly to map, including the app's own:

```csharp
app.MapFastSharpEndpoints(
    typeof(Program).Assembly,
    typeof(BillingGroup).Assembly);
```

**Use this when:** building a modular monolith or sharing an area across APIs. See [Mapping more than one assembly](assembly-scanning.md).

---

## 🚀 Recommended approach

Start with a **single project**, split out the domain when it grows, and move an area into its own **assembly** only when you need to. Endpoints and groups are written the same way at every stage.
