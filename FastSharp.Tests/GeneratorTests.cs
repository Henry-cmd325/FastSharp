using FastSharp.Generators;
using FastSharp.Modules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace FastSharp.Tests;

/// <summary>Runs the source generator on small programs and checks the code and diagnostics it produces.</summary>
public class GeneratorTests
{
    private const string Usings = """
        using FastSharp.Modules;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Routing;

        """;

    private static (string Source, IReadOnlyList<Diagnostic> Diagnostics) Run(string code)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(IEndpoint).Assembly.Location));

        var compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(Usings + code, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CSharpGeneratorDriver.Create(new FastSharpEndpointDiscoveryGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        var compileErrors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && !d.Id.StartsWith("FS", StringComparison.Ordinal));
        Assert.Empty(compileErrors);

        var source = output.SyntaxTrees.Skip(1).SingleOrDefault()?.ToString() ?? string.Empty;
        return (source, generatorDiagnostics);
    }

    [Fact]
    public void ValidProgram_GeneratesNestedMappingWithoutDiagnostics()
    {
        var (source, diagnostics) = Run("""
            namespace App.Features
            {
                public static class FeaturesGroup { public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/api"); }
            }
            namespace App.Features.Products
            {
                public static class ProductsGroup { public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/products"); }
            }
            namespace App.Features.Products.CreateProduct
            {
                public sealed class CreateProduct : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapPost("/", () => "created"); }
            }
            namespace App
            {
                public sealed class Health : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet("/health", () => "ok"); }
            }
            """);

        Assert.Empty(diagnostics);
        Assert.Contains("var group0 = global::App.Features.FeaturesGroup.Map(app);", source);
        Assert.Contains("var group1 = global::App.Features.Products.ProductsGroup.Map(group0);", source);
        Assert.Contains("global::App.Features.Products.CreateProduct.CreateProduct.Map(group1);", source);
        Assert.Contains("global::App.Health.Map(app);", source);
    }

    [Fact]
    public void TwoGroupsInOneNamespace_ReportsFS001()
    {
        var (_, diagnostics) = Run("""
            namespace App.Products;
            public static class ProductsGroup { public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/products"); }
            public static class OtherGroup { public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/other"); }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("FS001", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Theory]
    [InlineData("public static void Map(IEndpointRouteBuilder parent) { }")]
    [InlineData("internal static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup(\"/orders\");")]
    [InlineData("public static RouteGroupBuilder Map(RouteGroupBuilder parent) => parent.MapGroup(\"/orders\");")]
    public void GroupWithWrongMapSignature_ReportsFS002(string member)
    {
        var (source, diagnostics) = Run($$"""
            namespace App.Orders;
            public static class OrdersGroup { {{member}} }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("FS002", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.DoesNotContain("OrdersGroup", source);
    }

    [Fact]
    public void UnrelatedStaticClassWithMapMethod_IsIgnored()
    {
        var (_, diagnostics) = Run("""
            namespace App;
            public static class ProductMapping { public static string Map(int id) => id.ToString(); }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void SameRouteInTwoEndpoints_ReportsFS003()
    {
        var (_, diagnostics) = Run("""
            namespace App.Products
            {
                public static class ProductsGroup { public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) => parent.MapGroup("/Products"); }
            }
            namespace App.Products.GetProduct
            {
                public sealed class GetProduct : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet("/{id:int}", (int id) => id); }
            }
            namespace App.Products.FindProduct
            {
                public sealed class FindProduct : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet("{productId}/", (int productId) => productId); }
            }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("FS003", diagnostic.Id);
        Assert.Contains("GET /products/{}", diagnostic.GetMessage());
    }

    [Fact]
    public void SamePathWithDifferentVerbs_IsAllowed()
    {
        var (_, diagnostics) = Run("""
            namespace App;
            public sealed class GetThing : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet("/things", () => "get"); }
            public sealed class PostThing : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapPost("/things", () => "post"); }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void RouteFromConstant_TakesPartInDuplicateCheck()
    {
        var (_, diagnostics) = Run("""
            namespace App;
            public static class Routes { public const string Things = "/things"; }
            public sealed class A : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet(Routes.Things, () => "a"); }
            public sealed class B : IEndpoint { public static void Map(IEndpointRouteBuilder app) => app.MapGet("/things", () => "b"); }
            """);

        Assert.Equal("FS003", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("public abstract class Broken : IEndpoint { public static void Map(IEndpointRouteBuilder app) { } }")]
    [InlineData("public sealed class Broken<T> : IEndpoint { public static void Map(IEndpointRouteBuilder app) { } }")]
    [InlineData("public static class Outer { private sealed class Broken : IEndpoint { public static void Map(IEndpointRouteBuilder app) { } } }")]
    public void EndpointThatCannotBeMapped_ReportsFS004(string code)
    {
        var (source, diagnostics) = Run("namespace App;\n" + code);

        Assert.Equal("FS004", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("Broken", source);
    }
}
