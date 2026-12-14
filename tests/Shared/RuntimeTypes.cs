using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Tests;

/// <summary>
/// Which of the runtime's namespaces a .NET type of the runtime's own assemblies is declared in, for a test that
/// reads those assemblies by reflection. The compiler asks the same question of a SYMBOL, and of its assembly
/// first (<c>TypeSymbolExtensions.IsRuntimeProvided</c>); a test that walks the assemblies the runtime carries has
/// settled the assembly, and asks the namespace the compiler's lists name.
/// </summary>
internal static class RuntimeTypes
{
    /// <summary>Whether <paramref name="type"/> is declared in a namespace the runtime carries.</summary>
    public static bool IsInARuntimeNamespace(this Type type) => In(type, RuntimeProvidedTypeScanner.RuntimeNamespaces);

    /// <summary>Whether <paramref name="type"/> is declared in a namespace of the shared vocabulary.</summary>
    public static bool IsInAVocabularyNamespace(this Type type) => In(type, RuntimeProvidedTypeScanner.VocabularyNamespaces);

    /// <summary>Whether <paramref name="type"/> is declared in a namespace of the runtime whose twins eqc writes.</summary>
    public static bool IsInATranspiledNamespace(this Type type) =>
        type.IsInARuntimeNamespace() && !In(type, RuntimeProvidedTypeScanner.HandWrittenNamespaces);

    private static bool In(Type type, IEnumerable<string> roots) =>
        type.Namespace is { } space && roots.Any(root => space == root || space.StartsWith(root + ".", StringComparison.Ordinal));
}
