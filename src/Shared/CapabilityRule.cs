using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// What makes a constructor parameter a DEPENDENCY rather than a shape data arrives in.
///
/// <para>
/// Four places have to agree about this, and they live in two assemblies that cannot reference each
/// other: the parser (which says the twin's constructor asks the container for one it is not handed), the
/// layout of a construction (<c>ServicePlaces</c>, which hands a null C# leaves in its place), the factory
/// generator (which leaves it out of the factory's signature and fills it from the scope), and the emitter
/// (which decides whether an absent capability is an error). They agreed by being written out four times,
/// with a comment in each saying they must — which is the shape of a rule that is about to drift.
/// </para>
/// <para>
/// A drift here does not fail: a service becomes a value nobody passes, or a value the container is asked
/// for, which is a type error in neither language and surfaces three layers away. So the rule is one file,
/// linked into both, and answering it is not something any of them gets to do alone.
/// </para>
/// </summary>
internal static class CapabilityRule
{
    /// <summary>
    /// An interface from anywhere but System: what a container is keyed by, and what no payload carries, since a value
    /// of one is behaviour. The runtime's own interfaces are neither: <c>IReadOnlyList&lt;AccordionItem&gt;</c> is how a
    /// component receives its items, and an Accordion resolving its rows from a container is nonsense, which is exactly
    /// what the first version of this rule did.
    /// </summary>
    public static bool IsCapability(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Interface
        && type.ContainingNamespace?.ToDisplayString() is { } space
        && space != "System" && !space.StartsWith("System.", System.StringComparison.Ordinal);

    /// <summary>
    /// Whether a component's constructor parameter is a service the container fills, rather than a value its caller
    /// passes: a capability whose interface does not say otherwise (<see cref="IsAValue"/>). Asked of the interface alone,
    /// never of what declares the parameter: a page is built by the container and may be drawn by another component too,
    /// so the container hands a page its values as any caller does.
    /// <para>
    /// The interface says it, because nothing else can: <c>IClock</c> and <c>ITextInputFormatter</c> live in one
    /// assembly and one namespace, and only the second is a rule an author hands a field. Read as a service, the
    /// argument the author passed was dropped in the browser and nothing said so (#2070).
    /// </para>
    /// </summary>
    public static bool IsDependency(IParameterSymbol parameter)
    {
        // Of the parameter as it is declared: the T of `Cell<T>(T item)` is a value whatever a use closes it over, and the
        // twin, written once for every T, takes it as one.
        var type = parameter.OriginalDefinition.Type;
        return IsCapability(type) && !IsAValue(type);
    }

    /// <summary>Whether an interface says it is a value, never a service of a host's (<c>[NotAService]</c>).</summary>
    public static bool IsAValue(ITypeSymbol type)
    {
        foreach (var mark in type.GetAttributes())
            if (mark.AttributeClass?.Name == "NotAServiceAttribute"
                && mark.AttributeClass.ContainingNamespace?.ToDisplayString() == "eQuantic.UI.Primitives")
                return true;
        return false;
    }

    /// <summary>
    /// Whether the component says it cannot work without this one. `IClock clock` under an enabled
    /// nullable context is a promise the parameter is never null; `IClock? clock` is the author
    /// saying they handle the target that does not have it.
    /// <para>
    /// Code with annotations OFF gives no signal either way, and what runs throws for nothing there: a missing capability is
    /// null, handled by whoever wrote it. The build does ask for one (<see cref="IsOptional"/>).
    /// </para>
    /// </summary>
    public static bool IsRequired(IParameterSymbol parameter) =>
        parameter.NullableAnnotation == NullableAnnotation.NotAnnotated;

    /// <summary>
    /// Whether the component says it works without this one: <c>IClock? clock</c>, and, where annotations are off and no mark can say
    /// it, <c>IClock clock = null</c>, which .NET's container leaves null too. Any other the build refuses where no browser can have
    /// it, one the app registers nowhere or in a way only the server can build (EQ2116): the page would find null.
    /// </summary>
    public static bool IsOptional(IParameterSymbol parameter) =>
        parameter.NullableAnnotation == NullableAnnotation.Annotated
        || parameter is { NullableAnnotation: NullableAnnotation.None, HasExplicitDefaultValue: true };
}
