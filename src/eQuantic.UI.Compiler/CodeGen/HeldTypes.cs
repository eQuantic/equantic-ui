using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The types a component's code names where it holds a value as an <c>object</c>, or as an interface or a type parameter that says
/// nothing of it (<see cref="HeldPositions"/>, #3165): those it takes such a value for, by a cast, a type test or a pattern, in
/// any code the browser runs of it, and those of what it puts there, its prefetch included.
/// <para>
/// The component's module says how to build each (<c>$eq.heldTypes</c>), and the server writes a value by its type's name only where
/// that name is on the list (<see cref="HeldTypesFile"/>): a name that reaches the browser is one the page has already.
/// </para>
/// <para>
/// A type of the app's brings the classes below it, since a value taken for an <c>Animal</c> may be a <c>Dog</c>. An interface of a
/// collection brings the ones the browser holds. A scalar of .NET's, a tuple and a list of objects need no name: the runtime knows the
/// first, and the others are what they hold.
/// </para>
/// </summary>
internal sealed class HeldTypes
{
    /// <summary>.NET's own values, each of which the runtime builds by itself.</summary>
    private static readonly HashSet<string> Known = new(ActionTypes.Values.Select(type => type.FullName!), StringComparer.Ordinal);

    private readonly SortedDictionary<string, ITypeSymbol> _named = new(StringComparer.Ordinal);

    /// <param name="types">What the component's code puts in a held place (<see cref="PutIn"/>), what the code the browser runs takes
    /// one for (<see cref="BrowserCode.TakenFor"/>), and what a generic component closes its parameters over.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public HeldTypes(IEnumerable<ITypeSymbol> types, Compilation compilation)
    {
        foreach (var type in types)
            foreach (var named in NamesOf(type, compilation)) _named.TryAdd(ReflectionName.Of(named), named);
    }

    /// <summary>Each type by the name .NET writes it with (<c>Type.ToString()</c>), in the order of the names.</summary>
    public IReadOnlyDictionary<string, ITypeSymbol> Named => _named;

    /// <summary>Whether a value held as <paramref name="type"/> is one its type says nothing of. What a type parameter closes to is as
    /// unsaid to the one class every closing shares.</summary>
    public static bool IsHeld(ITypeSymbol? type) => type.UnwrapNullable() is { } held
        && (held is ITypeParameterSymbol or IDynamicTypeSymbol || held is INamedTypeSymbol named && HeldPositions.Holds(named.OriginalDefinition.MetadataFullName()));

    /// <summary>
    /// Whether a value of <paramref name="type"/> is held so, itself or in what it holds: a list, a dictionary, a tuple, a member of a
    /// record or a class, of a library the build has no source of too.
    /// </summary>
    public static bool Reaches(ITypeSymbol? type) => Reaches(type, new(SymbolEqualityComparer.Default));

    private static bool Reaches(ITypeSymbol? type, HashSet<ISymbol> entered) => type is not null
        && (IsHeld(type) || type is IArrayTypeSymbol array && Reaches(array.ElementType, entered)
            || OwnState.ReachedBy(type).Any(reached => IsHeld(reached) || reached.TypeArguments.Any(IsHeld) || HoldsAnything(reached)
                || !BoundaryShape.IsPlatform(reached) && !reached.Locations.Any(location => location.IsInSource) && entered.Add(reached.OriginalDefinition)
                    && reached.OriginalDefinition.GetMembers().OfType<IPropertySymbol>()
                        .Any(property => property is { IsStatic: false, DeclaredAccessibility: Accessibility.Public, Type: not ITypeParameterSymbol } && Reaches(property.Type, entered))));

    /// <summary>Whether a value held so crosses to a component: in one of its members, or as what a Server Action of it answers.</summary>
    public static bool CrossesTo(ComponentChain chain) => chain.Types.SelectMany(type => type.GetMembers())
        .Select(member => member is IMethodSymbol action ? ServerActionMark.IsOn(action) ? action.ReturnType : null
            : member.IsStatic ? null : member.TypeHeld())
        .Concat(chain.Types.SelectMany(type => type.InstanceConstructors).SelectMany(made => made.Parameters).Select(parameter => parameter.Type))
        .Any(Reaches);

    /// <summary>The types of what the component's own code puts in a held place, its prefetch and its Server Actions included.</summary>
    public static IReadOnlyCollection<ITypeSymbol> PutIn(ComponentChain chain, Compilation compilation) =>
        NodesOf(chain.Types, compilation).Select(at => at.Node is ExpressionSyntax put ? PutBy(put, at.Model) : null)
            .OfType<ITypeSymbol>().ToHashSet<ITypeSymbol>(SymbolEqualityComparer.Default);

    /// <summary>
    /// The generic components of the source <paramref name="component"/>'s own code makes, by a constructor or by a factory, closed over
    /// types it says, whose state is held as those parameters. The generic class cannot name what each closing holds, so the module that
    /// closes it does (<c>Grid(_dogs)</c>).
    /// </summary>
    public static IReadOnlyCollection<INamedTypeSymbol> ClosedBy(INamedTypeSymbol component, Compilation compilation) =>
        NodesOf([component], compilation).Where(at => at.Node is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax)
            .Select(at => at.Model.GetTypeInfo(at.Node).Type).OfType<INamedTypeSymbol>()
            .Where(made => made is { IsGenericType: true, TypeKind: TypeKind.Class } && Says(made) && made.Locations.Any(location => location.IsInSource)
                && made.AllInterfaces.Any(face => face.Name == "IServerPrefetch") && CrossesTo(made.OriginalDefinition.Chain(compilation)))
            .ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

    private static IEnumerable<(SyntaxNode Node, SemanticModel Model)> NodesOf(IEnumerable<INamedTypeSymbol> types, Compilation compilation) =>
        types.SelectMany(type => type.ReadDeclarations()).Select(reference => reference.GetSyntax()).SelectMany(declaration =>
            compilation.ModelOf(declaration.SyntaxTree) is { } model ? declaration.DescendantNodes().Select(node => (node, model)) : []);

    /// <summary>Whether a type goes through its items without saying what they are: an <c>IEnumerable</c>, an <c>ArrayList</c>.</summary>
    public static bool HoldsAnything(INamedTypeSymbol type) => BoundaryShape.IsPlatform(type) && !type.IsGenericType
        && type.SpecialType != SpecialType.System_String
        && type.AllInterfaces.Prepend(type).Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable)
        && !type.AllInterfaces.Prepend(type).Any(face => face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
            || face.IsNamed("System.Collections.IDictionary"));

    /// <summary>The type <paramref name="node"/> takes a held value for: a cast's, an <c>is</c>'s, an <c>as</c>'s, a pattern's, a
    /// constant's it is compared with, and one a loop or a call names for the items of a sequence of them.</summary>
    public static ITypeSymbol? TakenFor(SyntaxNode node, SemanticModel model) => node switch
    {
        CastExpressionSyntax cast when IsHeld(model.GetTypeInfo(cast.Expression).Type) => model.GetTypeInfo(cast).Type,
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression or (int)SyntaxKind.AsExpression } test
            when IsHeld(model.GetTypeInfo(test.Left).Type) => model.GetTypeInfo(test.Right).Type,
        PatternSyntax => model.GetOperation(node) switch
        {
            IDeclarationPatternOperation named when IsHeld(named.InputType) => named.MatchedType,
            ITypePatternOperation named when IsHeld(named.InputType) => named.MatchedType,
            IRecursivePatternOperation named when IsHeld(named.InputType) => named.MatchedType,
            IConstantPatternOperation constant when IsHeld(constant.InputType) => Unconverted(constant.Value)?.Type,
            _ => null,
        },
        CaseSwitchLabelSyntax { Parent.Parent: SwitchStatementSyntax asked } label when IsHeld(model.GetTypeInfo(asked.Expression).Type) =>
            model.GetTypeInfo(label.Value).Type,
        ForEachStatementSyntax loop when IsHeld(model.GetForEachStatementInfo(loop).ElementType) => model.GetDeclaredSymbol(loop)?.Type,
        GenericNameSyntax { Identifier.ValueText: "OfType" or "Cast" } name
            when model.GetSymbolInfo(name).Symbol is IMethodSymbol { TypeArguments: [var wanted] } => wanted,
        _ => null,
    };

    /// <summary>
    /// The type of a value <paramref name="node"/> gives a held place. One handed to a method of .NET's that only reads it, a format's
    /// argument above all, is held nowhere the server writes.
    /// </summary>
    private static ITypeSymbol? PutBy(ExpressionSyntax node, SemanticModel model)
    {
        if (node is CastExpressionSyntax cast)
            return IsHeld(model.GetTypeInfo(cast).Type) && model.GetTypeInfo(cast.Expression).Type is { } type && !IsHeld(type) ? type : null;
        if (node is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } test && IsHeld(model.GetTypeInfo(test).Type))
            return model.GetTypeInfo(test.Left).Type;
        if (model.GetTypeInfo(node) is not { Type: { } given, ConvertedType: { } taken } || IsHeld(given) || !IsHeld(taken)) return null;
        return node.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call }
            && model.GetSymbolInfo(call).Symbol is IMethodSymbol asked && BoundaryShape.IsPlatform(asked.ContainingType)
            && !HeldChanges.ChangesACollection(asked.Name) ? null : given;
    }

    private static IOperation? Unconverted(IOperation? value) => value is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : value;

    /// <summary>Whether nothing the browser holds stands for a value of <paramref name="type"/>: a function, a stream, a type of the
    /// server's. Its text there is no text .NET writes, so the build refuses one it sees put in a held member.</summary>
    public static bool Refuses(ITypeSymbol? type, Compilation compilation)
    {
        if (type.UnwrapNullable() is not { TypeKind: not TypeKind.Error } given || IsHeld(given) || given is ITypeParameterSymbol) return false;
        if (given is IArrayTypeSymbol { Rank: 1 }) return false;
        if (given is not INamedTypeSymbol named) return true;
        return !IsKnown(named) && !named.IsAnonymousType && Boxing(named) is null && !IsASequence(named) && !NamesOf(named, compilation).Any();
    }

    private static IReadOnlyList<ITypeSymbol>? Boxing(INamedTypeSymbol type) => Strategies.Boxing.ItemsOf(type);

    /// <summary>What the runtime reads with no name of a type's: a value of .NET's, and JSON, which is the data it is.</summary>
    private static bool IsKnown(INamedTypeSymbol type) => type.MetadataFullName() is var name
        && (Known.Contains(name) || name is "System.Text.Json.JsonElement" or "System.Text.Json.JsonDocument" or "System.Dynamic.ExpandoObject"
            || name.StartsWith("System.Text.Json.Nodes.", StringComparison.Ordinal));

    private static bool IsASequence(INamedTypeSymbol type) => type.SpecialType == SpecialType.System_Collections_IEnumerable
        || BoundaryShape.IsPlatform(type) && type.AllInterfaces.Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable);

    /// <summary>The types a value taken for, or put as, a <paramref name="type"/> may be of that need a name to be built.</summary>
    private static IEnumerable<ITypeSymbol> NamesOf(ITypeSymbol? type, Compilation compilation)
    {
        type = type.UnwrapNullable();
        if (type is IArrayTypeSymbol { Rank: 1 } array) return Says(array) ? [array] : [];
        // A closing over a type parameter is another type for each one, which the generic code cannot say.
        if (type is not INamedTypeSymbol named || named.TypeKind == TypeKind.Error || !Says(named)) return [];
        if (Boxing(named) is { } items) return items.SelectMany(item => NamesOf(item, compilation));
        if (IsHeld(named) || IsKnown(named) || named.TypeKind == TypeKind.Delegate || named.IsAnonymousType || named.IsHostOnly()) return [];
        if (named.TypeKind == TypeKind.Enum) return [named];
        if (BoundaryShape.IsSequence(named)) return [compilation.CreateArrayTypeSymbol(named.TypeArguments[0]), .. Concrete(named.TypeArguments, compilation, "List`1")];
        if (named.IsDictionary())
            return named.TypeKind == TypeKind.Interface ? Concrete(named.TypeArguments, compilation, "Dictionary`2", "SortedDictionary`2", "SortedList`2") : [named];
        if (BoundaryShape.CollectionClass(named) is not null)
            return named.TypeKind == TypeKind.Interface ? Concrete(named.TypeArguments, compilation, "HashSet`1", "SortedSet`1") : [named];
        if (BoundaryShape.IsPlatform(named)) return [];
        return DerivedClasses.Of(named, compilation).Where(below => !below.IsGenericType && !below.IsHostOnly())
            .Concat(named is { TypeKind: TypeKind.Struct } or { TypeKind: TypeKind.Class, IsAbstract: false } ? [named] : [])
            .Where(one => !IsOverAPackages(one));
    }

    /// <summary>Whether a class is a package's with no twin, or stands on one, so the browser has nothing to build one with: a cast to it
    /// still only says a type, and what puts one in a held place is refused there (<see cref="Refuses"/>).</summary>
    private static bool IsOverAPackages(INamedTypeSymbol type)
    {
        for (var one = type; one is not null; one = one.BaseType)
            if (one.IsPackages()) return true;
        return false;
    }

    private static IEnumerable<ITypeSymbol> Concrete(IReadOnlyList<ITypeSymbol> arguments, Compilation compilation, params string[] names) =>
        names.Select(name => compilation.GetTypeByMetadataName("System.Collections.Generic." + name)?.Construct([.. arguments])).OfType<ITypeSymbol>();

    private static bool Says(ITypeSymbol type) => !type.MentionsTypeParameter();
}
