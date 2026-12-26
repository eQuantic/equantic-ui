using System.Threading;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What one component carries from its server render to the browser, as eqc writes its twin's adoption of it: the
/// <c>[assembly: HydratedMember(...)]</c> entries the source generator wrote into the component's assembly, which reach
/// eqc's compilation among the generated sources it already reads, and what a base of ANOTHER project holds, which
/// that generator cannot see and eqc describes from the project's source, by the same rule
/// (<see cref="ComponentDescription"/>, #2958). A component whose own project ran no generator, a plain class library's, is
/// described whole here.
/// <para>
/// The server writes a component's state from the same two, the second read from the file the build writes beside the
/// bundle (<see cref="HydrationFile"/>), so the twin adopts exactly what the
/// server sends, each value under the name the twin declares (<see cref="StringExtensions.ToCamelCase"/>,
/// the rule the two share) and coerced by its C# type. A type is matched by the metadata name the
/// manifest records, resolved by the compilation itself (<c>GetTypeByMetadataName</c>), so no second
/// spelling of that name lives here.
/// </para>
/// </summary>
internal sealed class HydrationManifest
{
    private const string Hydrated = "eQuantic.UI.Primitives.HydratedMemberAttribute";
    private const string HandedMember = "eQuantic.UI.Primitives.HandedMemberAttribute";

    /// <summary>
    /// Each value the component carries: the twin's name for it, the C# member that holds it with its
    /// type, and the projection it crosses as when it is a server value (null when it crosses whole).
    /// </summary>
    public IReadOnlyList<CarriedValue> Carried { get; private init; } = [];

    /// <summary>The slots the twin holds the captured parameters in that the component's parent hands it, one that never
    /// crosses included: a controller, by its instance, still says who a row is.</summary>
    public IReadOnlyCollection<string> Handed { get; private init; } = [];

    /// <summary>What eqc described of it, or null where its assembly says it all.</summary>
    public DescribedComponent? Described { get; private init; }

    /// <summary>What the component's code would lose on its way to the browser, where the generator could not say so: an
    /// EQ2114 or an EQ2117, in the file it is written in.</summary>
    public IReadOnlyList<CompilationError> Broken { get; private init; } = [];

    /// <summary>The manifest of <paramref name="component"/>, which <paramref name="compilation"/> declares.</summary>
    /// <param name="component">The component.</param>
    /// <param name="compilation">The compilation that declares it.</param>
    /// <param name="isPage">Whether the container builds it (<see cref="ServiceRegistrations.IsPage"/>).</param>
    public static HydrationManifest Of(INamedTypeSymbol component, Compilation compilation, bool isPage)
    {
        var written = Written(component, compilation).ToList();
        var handed = Entries(HandedMember, component, compilation)
            .Select(attribute => attribute.ConstructorArguments is [_, { Value: string declaring }, { Value: string member }]
                ? ParameterOf(OnChain(component, compilation.GetTypeByMetadataName(declaring)), member)?.HeldSlot()
                : null)
            .OfType<string>().ToHashSet(StringComparer.Ordinal);

        var isMarked = ManifestMark.Marks(compilation.Assembly);
        if (isMarked && !StandsOnAnotherProject(component)
            || ComponentDescription.Of(component, isPage, new BuildSource(compilation), CancellationToken.None) is not { } description)
            return new HydrationManifest { Carried = [.. written.Select(member => member.Carried)], Handed = handed };

        // The generator said what its own compilation declares, and the rest is said here. A server value kept in a
        // library's property is both's: the generator saw the page read it, and the library's own code reads it too, so
        // what is said here is the whole of it and stands in the other's place.
        bool IsOurs(ISymbol member) => !isMarked
            || !SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, component.ContainingAssembly);
        var described = description.Carried(isPage).Where(member => IsOurs(member.Member))
            .OrderBy(member => member.DeclaringType, StringComparer.Ordinal).ThenBy(member => member.Name, StringComparer.Ordinal)
            .ToList();
        // All of them: the generator names what a component is handed only beside something of it that crosses, which may be
        // the library's alone.
        handed.UnionWith(description.Handed(isPage).OfType<IParameterSymbol>().Select(parameter => parameter.HeldSlot()));
        return new HydrationManifest
        {
            Carried =
            [
                .. written.Where(entry => !described.Any(member => member.DeclaringType == entry.Declaring && member.Name == entry.Member))
                    .Select(entry => entry.Carried),
                .. described.Select(member => new CarriedValue(member.Member.TwinSlot(), member.Member, member.Member.TypeHeld(), member.Projection)),
            ],
            Handed = handed,
            // One that stands on another project is listed with nothing too, so the server knows it was read.
            Described = described.Count == 0 && !StandsOnAnotherProject(component) ? null : new DescribedComponent(
                compilation.Assembly.Name, component.MetadataFullName(),
                described.Select(member => new DescribedMember(member.DeclaringType, member.Name, member.Kind, member.Projection)).ToList()),
            // Whichever file it is written in: what the generator could say stopped the build before this ran, so what is
            // left in the app's own file is what only a library's body tells, a property of it that answers the server value.
            Broken =
            [
                .. description.Filled(isPage).Select(filled => ErrorOf(BoundaryRule.HostHandFilledIn, filled.Stop)),
                .. description.Escapes(isPage).Select(stop => ErrorOf(BoundaryRule.ServerValueEscapes, stop)),
            ],
        };
    }

    /// <summary>Whether a base of the component is source of another project, which its own assembly's manifest leaves out.</summary>
    private static bool StandsOnAnotherProject(INamedTypeSymbol component)
    {
        for (var type = component.BaseType; type is not null; type = type.BaseType)
            if (type.OriginalDefinition.DeclaringSyntaxReferences.Length > 0
                && !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, component.ContainingAssembly))
                return true;
        return false;
    }

    private static CompilationError ErrorOf(BoundaryRule rule, BoundaryStop stop)
    {
        var at = stop.Location.GetLineSpan();
        return new CompilationError
        {
            Code = rule.Code,
            SourcePath = at.Path,
            Line = at.StartLinePosition.Line + 1,
            Column = at.StartLinePosition.Character + 1,
            Message = string.Format(System.Globalization.CultureInfo.InvariantCulture, rule.Message,
                stop.Page, stop.Value, stop.Expression, stop.Reason),
            Mistake = $"{rule.Code} {at.Path}:{stop.Location.SourceSpan}: {stop.Value}: {stop.Reason}",
        };
    }

    /// <summary>What the generator wrote of the component.</summary>
    private static IEnumerable<(string Declaring, string Member, CarriedValue Carried)> Written(
        INamedTypeSymbol component, Compilation compilation)
    {
        foreach (var attribute in Entries(Hydrated, component, compilation))
        {
            if (attribute.ConstructorArguments is not
                [_, { Value: string declaringName }, { Value: string member }, { Value: int kind }])
                continue;

            var projection = attribute.NamedArguments
                .Where(argument => argument.Key == "Projection")
                .Select(argument => argument.Value.Value as string)
                .FirstOrDefault();
            // Under the slot the twin keeps it in: a property's own store is beside its name, an override's its own, and a
            // captured parameter's where the instance holds it.
            var held = MemberOf(OnChain(component, compilation.GetTypeByMetadataName(declaringName)), member, kind);
            yield return (declaringName, member, new CarriedValue(held?.TwinSlot() ?? member.ToCamelCase(), held, held.TypeHeld(), projection));
        }
    }

    /// <summary>The attributes of one name the generator wrote for <paramref name="component"/>.</summary>
    private static IEnumerable<AttributeData> Entries(string name, INamedTypeSymbol component, Compilation compilation) =>
        compilation.Assembly.GetAttributes().Where(attribute =>
            attribute.AttributeClass?.ToDisplayString() == name
            && attribute.ConstructorArguments is [{ Value: string componentName }, ..]
            && SymbolEqualityComparer.Default.Equals(compilation.GetTypeByMetadataName(componentName), component.OriginalDefinition));

    /// <summary>
    /// The type the manifest names, as the component's chain constructs it: an inherited member of
    /// <c>LoadingPage&lt;long&gt;</c> is a <c>List&lt;long&gt;</c>, where the definition the manifest's name resolves
    /// to declares a <c>List&lt;T&gt;</c>, which no spec can say how to coerce.
    /// </summary>
    private static INamedTypeSymbol? OnChain(INamedTypeSymbol component, INamedTypeSymbol? definition)
    {
        if (definition is null) return null;
        for (var type = component; type is not null; type = type.BaseType)
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, definition.OriginalDefinition))
                return type;
        return definition;
    }

    private static IPropertySymbol? PropertyOf(INamedTypeSymbol? declaring, string member) =>
        declaring?.GetMembers(member).OfType<IPropertySymbol>().FirstOrDefault();

    /// <summary>The member an entry names, by the kind it was declared with.</summary>
    private static ISymbol? MemberOf(INamedTypeSymbol? declaring, string member, int kind) => kind switch
    {
        // HydratedMemberKind.Field
        0 => declaring?.GetMembers(member).OfType<IFieldSymbol>().FirstOrDefault(),
        // HydratedMemberKind.Property, and HydratedMemberKind.BackingField, whose store is of the property's type
        1 or 3 => PropertyOf(declaring, member),
        // HydratedMemberKind.CapturedParameter: a parameter of the primary constructor.
        2 => ParameterOf(declaring, member),
        _ => null,
    };

    /// <summary>The parameter an entry names, the primary constructor's where one of another constructor shares its name.</summary>
    private static IParameterSymbol? ParameterOf(INamedTypeSymbol? declaring, string member) =>
        declaring?.InstanceConstructors
            .SelectMany(constructor => constructor.Parameters)
            .Where(parameter => parameter.Name == member)
            .OrderByDescending(parameter => parameter.IsPrimaryConstructorParameter())
            .FirstOrDefault();
}
