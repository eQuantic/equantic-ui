using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// What says the source generator read an assembly's components, whether it named anything of them or not. An assembly
/// without it is one the generator never ran over, a plain class library's, whose components eqc describes (#2958).
/// </summary>
internal static class ManifestMark
{
    public const string Key = "eQuantic.HydrationManifest";

    /// <summary>Whether <paramref name="assembly"/> carries it.</summary>
    public static bool Marks(IAssemblySymbol assembly) => assembly.GetAttributes().Any(attribute =>
        attribute.AttributeClass?.Name == "AssemblyMetadataAttribute"
        && attribute.ConstructorArguments.FirstOrDefault().Value is Key);
}
