using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace FastSharp.Modules.Registry;

/// <summary>
/// Points from an assembly to the registry that the FastSharp source generator emitted for it.
/// Emitted by the generator; not intended for manual use.
/// </summary>
/// <param name="registryType">The generated <see cref="IFastSharpAssemblyRegistry"/> implementation.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class FastSharpRegistryAttribute(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type registryType) : Attribute
{
    /// <summary>Gets the generated registry type.</summary>
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public Type RegistryType { get; } = registryType;
}

internal static class FastSharpRegistry
{
    // The attribute keeps the registry's constructor for the trimmer, so this lookup is safe under Native AOT.
    // Unlike a module initializer, it also works for a class library whose code has not run yet.
    public static IFastSharpAssemblyRegistry GetRequired(Assembly assembly)
    {
        var attribute = assembly.GetCustomAttribute<FastSharpRegistryAttribute>();
        if (attribute is not null && Activator.CreateInstance(attribute.RegistryType) is IFastSharpAssemblyRegistry registry)
        {
            return registry;
        }

        throw new InvalidOperationException($"FastSharp requires source-generated endpoint metadata for assembly '{assembly.GetName().Name}'. Make sure the assembly references FastSharp.Modules, which runs the FastSharp source generator.");
    }
}
