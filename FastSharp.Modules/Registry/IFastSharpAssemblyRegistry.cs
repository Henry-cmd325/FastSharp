using System.ComponentModel;

namespace FastSharp.Modules.Registry;

/// <summary>
/// Implemented by the code that the FastSharp source generator emits for each assembly.
/// Not intended for manual implementation.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IFastSharpAssemblyRegistry
{
    /// <summary>Maps every endpoint group and endpoint of the assembly.</summary>
    /// <param name="app">The application's endpoint route builder.</param>
    void MapEndpoints(IEndpointRouteBuilder app);
}
