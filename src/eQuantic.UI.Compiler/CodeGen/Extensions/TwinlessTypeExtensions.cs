using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The types the browser has no name for: declared in no source the build compiles (a referenced
/// project's types are, and become modules, #624) and with no twin in the runtime. The platform's types
/// are among them, and what of them the browser answers is what a strategy translates. A PACKAGE's types
/// are the rest, the SDK's own packages the runtime has nothing of among them (#2552): no strategy
/// translates any of their members, and a class of one named in a module is a ReferenceError at the page's
/// first render (#822). The call fence, the read fence, a construction and a method group all ask these, so
/// their refusals agree.
/// </summary>
internal static class TwinlessTypeExtensions
{
    /// <summary>Whether the browser has neither a module nor a twin of <paramref name="type"/>. A type the
    /// model could not bind is no type at all, and is EQ2006's where the model is to be trusted. An array is a
    /// JavaScript array: it is declared nowhere and belongs to no assembly, which read as a package's type and
    /// refused <c>o is int[]</c>.</summary>
    internal static bool IsTwinless(this ITypeSymbol type) =>
        type.TypeKind is not (TypeKind.Error or TypeKind.TypeParameter or TypeKind.Dynamic or TypeKind.Array)
        && !type.Locations.Any(location => location.IsInSource) && !type.HasARuntimeTwin();

    /// <summary>Whether <paramref name="type"/> is a package's: twinless, and no type of the platform's,
    /// whose members the strategies translate.</summary>
    internal static bool IsPackages(this ITypeSymbol type) => type.IsTwinless() && !BoundaryShape.IsPlatform(type);

    /// <summary>Why a refusal of a package's type has no translation: where the type comes from.</summary>
    internal static string PackageReason(this ITypeSymbol type) =>
        $"'{type.ToDisplayString()}' comes from '{type.ContainingAssembly?.Name}', an assembly the build has no "
        + "source for, and the runtime has no twin of it";

    /// <summary>What a refusal of a package's type offers instead. The web realizer's assembly is one every app has
    /// already, so nothing the app references would change the answer there.</summary>
    internal static string PackageRemedy(this ITypeSymbol type) =>
        type.ContainingAssembly?.Name == WebRealizer
            ? "Read a value of it where the browser is handed one, and build or test one in server code, a [ServerAction] or a "
              + "[ServerOnly] method."
            : "Use it in a [ServerAction] and hand the browser what it answers, or reference the project it is written "
              + "in, or a package of it that carries its sources, whose types the build compiles.";

    /// <summary>
    /// Whether the runtime has a twin of <paramref name="type"/>: a type of an assembly the runtime carries, or one
    /// that says the runtime provides it (<c>[RuntimeProvided]</c>), which is what a module imports from it
    /// (<see cref="TypeSymbolExtensions.IsRuntimeProvided"/>). Never the name of its assembly: every assembly named
    /// <c>eQuantic.UI.*</c> was taken for one the runtime ships, and it has nothing of the chart adapters, of Lottie or
    /// of a design language, so a page that named a type of theirs wrote a name nothing defines (#2552), as one that
    /// named the eQuantic.Core family's had (#822). An attribute's class is C#'s own, read by the compiler and never
    /// a value in the browser. <c>EveryTypeOfTheFamilyHasATwinOrIsRefusedTests</c> holds the answer to what the runtime
    /// exports. The call fence, the read fence, a construction and a method group all ask this one predicate.
    /// </summary>
    internal static bool HasARuntimeTwin(this ITypeSymbol type) =>
        type is INamedTypeSymbol named && named.IsRuntimeProvided() && !named.IsAnAttribute();

    /// <summary>Whether <paramref name="type"/> derives from <see cref="Attribute"/>.</summary>
    private static bool IsAnAttribute(this INamedTypeSymbol type)
    {
        for (var at = type.BaseType; at is not null; at = at.BaseType)
            if (at is { Name: nameof(Attribute), ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true } })
                return true;
        return false;
    }

    /// <summary>Whether an assembly is one of the SDK's own.</summary>
    internal static bool IsSdk(this IAssemblySymbol assembly) =>
        assembly.Name == SdkAssembly || assembly.Name.StartsWith(SdkAssembly + ".", StringComparison.Ordinal);

    /// <summary>The name the SDK's assemblies share, as the packages that carry them are named.</summary>
    private const string SdkAssembly = "eQuantic.UI";

    /// <summary>The assembly of the web's own types: the document's elements, their styles and their events.</summary>
    private const string WebRealizer = SdkAssembly + ".Web";
}
