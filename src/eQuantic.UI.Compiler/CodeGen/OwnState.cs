using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What the values of a type keep and do not show, so no wire carries it (#2922).
/// <para>
/// The wire is what <c>System.Text.Json</c> writes: a value's public properties, and what <c>[JsonInclude]</c> adds
/// (<see cref="WireMember"/>). A field is shown when a property the wire carries keeps its value there, or answers with it
/// (<c>Items =&gt; _items</c>, <c>Items =&gt; _items.AsReadOnly()</c>). Any other field is the object's own, and so are a
/// delegate, an event, a primary constructor's parameter a member reads, and the store a base keeps for a property a
/// derived class answers alone. A lock is not: each side has its own.
/// </para>
/// <para>
/// A value loses its class too, which the wire does not name: one held as an interface or an abstract class of the app's,
/// one held as a class others derive from, and a collection of the app's own, which crosses as the list of its items.
/// </para>
/// <para>
/// A record and a struct are values, whose private fields start as their constructor says in the browser (#590), so only
/// what they hold is asked, and so is a class of the SDK's, whose twin the runtime ships.
/// </para>
/// </summary>
internal sealed class OwnState(Compilation compilation)
{
    private readonly Dictionary<INamedTypeSymbol, IReadOnlyList<HiddenMember>> _hidden = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Each type a value of <paramref name="type"/> is or reaches whose values the wire does not carry whole: through an
    /// array, a collection, a tuple, or a member the wire carries.
    /// </summary>
    public IReadOnlyList<KeptState> In(ITypeSymbol type)
    {
        var found = new List<KeptState>();
        foreach (var named in ReachedBy(type))
        {
            if (IsUnnamed(named)) found.Add(new KeptState(named, KeptReason.Unnamed, []));
            // A record is rebuilt by its own map, which holds all of it, on the twin of the record its member says (#3179).
            if (IsARecordOfTheSource(named) && DerivedClasses.Of(named, compilation).Any()) found.Add(new KeptState(named, KeptReason.Derived, []));
            if (!IsAClassOfTheSource(named)) continue;
            if (IsACollection(named))
            {
                found.Add(new KeptState(named, KeptReason.Listed, []));
                continue;
            }

            if (DerivedClasses.Of(named, compilation).Any()) found.Add(new KeptState(named, KeptReason.Derived, []));
            if (HiddenIn(named) is { Count: > 0 } hidden) found.Add(new KeptState(named, KeptReason.Hides, hidden));
        }

        return found;
    }

    /// <summary>Whether <paramref name="type"/> is a plain class eqc reads the source of, which its instances' state is read from.</summary>
    public static bool IsAClassOfTheSource(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsRecord: false, IsAbstract: false } && IsWritten(type);

    private static bool IsARecordOfTheSource(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsRecord: true, IsAbstract: false } && IsWritten(type) && !IsACollection(type);

    /// <summary>
    /// Whether <paramref name="type"/> is an interface or an abstract class of the source, whose values are of a class
    /// the wire does not name. A collection's elements cross all the same.
    /// </summary>
    public static bool IsUnnamed(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Interface } or { TypeKind: TypeKind.Class, IsAbstract: true }
        && IsWritten(type) && !IsACollection(type);

    /// <summary>
    /// <paramref name="type"/> and every type a value of it holds: the elements of an array or a collection, the parts of
    /// a tuple, and the members the wire carries. A type the build has no source of is reached and not entered. One that
    /// holds itself with a longer argument each time (<see cref="Deepest"/>) is followed as far as its spec describes it.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> ReachedBy(ITypeSymbol type)
    {
        var deepest = Nesting(type) + Deepest;
        var seen = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var waiting = new Queue<ITypeSymbol>([type]);
        while (waiting.TryDequeue(out var at))
        {
            if (Nesting(at) > deepest || !seen.Add(at)) continue;
            if (at is IArrayTypeSymbol array) waiting.Enqueue(array.ElementType);
            if (at is not INamedTypeSymbol named) continue;
            yield return named;
            foreach (var argument in named.TypeArguments) waiting.Enqueue(argument);
            if (!IsWritten(named)) continue;
            foreach (var field in ShownFields(named)) waiting.Enqueue(field.Type);
            foreach (var property in Shown(named))
            {
                waiting.Enqueue(property.Type);
                // What the browser makes of it is what the field holds, where the class's own code runs.
                if (ClassTwin.StoreOf(property) is { Type: var kept }) waiting.Enqueue(kept);
            }
        }
    }

    /// <summary>
    /// <paramref name="type"/> and what is compared, and written into a text, with it: the parts of a tuple, and the members of a
    /// record, which C# writes the equality and the text of (<c>record Drawing(Shape Main)</c>). A list one holds is compared as
    /// the object it is.
    /// </summary>
    public static IEnumerable<ITypeSymbol> PartsOf(ITypeSymbol type)
    {
        var deepest = Nesting(type) + Deepest;
        var seen = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var waiting = new Queue<ITypeSymbol>([type]);
        while (waiting.TryDequeue(out var at))
        {
            if (Nesting(at) > deepest || !seen.Add(at)) continue;
            yield return at;
            if (at.UnwrapNullable() is not INamedTypeSymbol named) continue;
            if (!SymbolEqualityComparer.Default.Equals(named, at)) waiting.Enqueue(named);
            if (named.IsTupleType) foreach (var element in named.TupleElements) waiting.Enqueue(element.Type);
            else if (named.IsRecord)
                foreach (var field in ChainOf(named).SelectMany(owner => owner.GetMembers()).OfType<IFieldSymbol>().Where(field => !field.IsStatic))
                    waiting.Enqueue(field.Type);
        }
    }

    /// <summary>
    /// How far a generic type that holds itself with a longer argument each time, <c>Tree&lt;T&gt;</c> with a
    /// <c>Tree&lt;List&lt;T&gt;&gt;</c>, is followed. Each is another type, so nothing says the walk was there already.
    /// </summary>
    public const int Deepest = 8;

    /// <summary>How deep the arguments of <paramref name="type"/> nest: 2 for <c>List&lt;List&lt;int&gt;&gt;</c>.</summary>
    private static int Nesting(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => 1 + Nesting(array.ElementType),
        INamedTypeSymbol { TypeArguments: { Length: > 0 } arguments } => 1 + arguments.Max(Nesting),
        _ => 0,
    };

    /// <summary>
    /// The members the wire carries of a value of <paramref name="type"/>, each as the most derived type of the chain declares
    /// it. One a derived type overrides or hides is none of them, even where a <c>[JsonIgnore]</c> keeps off the wire the one
    /// that takes its name.
    /// </summary>
    public static IEnumerable<ISymbol> Written(INamedTypeSymbol type) =>
        (type.TypeKind == TypeKind.Interface ? type.AllInterfaces.Prepend(type) : ChainOf(type)).SelectMany(at => at.GetMembers())
            .Where(WireMember.HasItsName)
            .GroupBy(member => member.Name, StringComparer.Ordinal)
            .Select(same => same.First())
            .Where(WireMember.IsWritten);

    /// <summary>
    /// The properties among them. None for a collection of the app's own, which is written as the list of its items.
    /// </summary>
    public static IReadOnlyList<IPropertySymbol> Shown(INamedTypeSymbol type) =>
        IsACollection(type) ? [] : Written(type).OfType<IPropertySymbol>().ToList();

    /// <summary>The fields <c>[JsonInclude]</c> adds to them.</summary>
    public static IReadOnlyList<IFieldSymbol> ShownFields(INamedTypeSymbol type) => type.TypeKind == TypeKind.Interface || IsACollection(type) ? [] :
        Written(type).OfType<IFieldSymbol>().ToList();

    /// <summary>The types of what a value of <paramref name="type"/> holds in a row: an array's element, a collection's arguments.</summary>
    public static IReadOnlyList<ITypeSymbol> ItemsOf(ITypeSymbol? type) => type switch
    {
        IArrayTypeSymbol array => [array.ElementType],
        INamedTypeSymbol named => named.TypeArguments,
        _ => [],
    };

    /// <summary>The collections of the app's own a value of <paramref name="type"/> is, or holds in a row: <c>Tags</c> of
    /// <c>List&lt;Tags&gt;</c>.</summary>
    public static IEnumerable<INamedTypeSymbol> CollectionsIn(ITypeSymbol type) => type is INamedTypeSymbol named && IsAClassOfTheSource(named)
        ? IsACollection(named) ? [named] : []
        : IsThePlatforms(type) ? ItemsOf(type).SelectMany(CollectionsIn) : [];

    /// <summary>Whether a value of <paramref name="type"/> holds what it does in a row, or by a key.</summary>
    public static bool IsARow(ITypeSymbol type) => IsThePlatforms(type);

    /// <summary>Whether a value of <paramref name="type"/> is an object of the app's, or holds them in a row.</summary>
    public static bool IsAnObjectOrObjects(ITypeSymbol type) =>
        type is INamedTypeSymbol named && (IsAClassOfTheSource(named) && !IsACollection(named) || IsUnnamed(named))
        || IsThePlatforms(type) && ItemsOf(type).Any(IsAnObjectOrObjects);

    /// <summary>Whether the wire carries a value of <paramref name="type"/> as the list it enumerates.</summary>
    public static bool IsACollection(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable);

    /// <summary>
    /// The field a property answers with and nothing else, which is where what the wire says of the property belongs:
    /// <c>_items</c> for <c>Items =&gt; _items</c>, and the property itself where it keeps its own value
    /// (<c>{ get; set =&gt; field = value.Trim(); }</c>). Null for one that works its answer out, a cast between two values
    /// included: <c>Score =&gt; (int)_score</c> does not say what the field holds.
    /// </summary>
    public static FieldAnswer? FieldBehind(IPropertySymbol property)
    {
        foreach (var reference in property.OriginalDefinition.ReadDeclarations())
        {
            if (reference.GetSyntax() is not PropertyDeclarationSyntax declaration) continue;
            var getter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
            var answer = (declaration.ExpressionBody ?? getter?.ExpressionBody)?.Expression
                ?? (getter?.Body?.Statements is [ReturnStatementSyntax { Expression: { } returned }] ? returned : null);
            if (answer is not null)
                return FieldIn(answer, property) is { } found && IsTheSame(found.Field.TypeHeld(), property.Type) ? found : null;
            if (getter is { Body: null }) return new FieldAnswer(property, IsWhole: true);
        }

        return null;
    }

    /// <summary>
    /// The field <paramref name="answer"/> is, through parentheses, a <c>!</c>, a cast, a view of a list
    /// (<c>AsReadOnly()</c>) and a copy of one. What stands in for a null (<c>_name ?? "none"</c>) leaves the answer short
    /// of the field, but for an empty list, which says no more than none (<c>_items ??= []</c>).
    /// </summary>
    private static FieldAnswer? FieldIn(ExpressionSyntax answer, IPropertySymbol property) => answer switch
    {
        ParenthesizedExpressionSyntax inner => FieldIn(inner.Expression, property),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure => FieldIn(sure.Operand, property),
        CastExpressionSyntax cast => FieldIn(cast.Expression, property),
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } or => OrAnother(FieldIn(or.Left, property)),
        AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceAssignmentExpression } made => OrAnother(FieldIn(made.Left, property)),
        InvocationExpressionSyntax
        {
            ArgumentList.Arguments.Count: 0,
            Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: var name } view,
        } when name is "AsReadOnly" or "ToList" or "ToArray" or "AsEnumerable" => FieldIn(view.Expression, property) is { } found
            && (name == "AsReadOnly" ? IsThePlatforms(found.Field.TypeHeld()) : IsAList(found.Field)) ? found : null,
        CollectionExpressionSyntax { Elements: [SpreadElementSyntax spread] } => FieldIn(spread.Expression, property) is { } found
            && IsAList(found.Field) ? found : null,
        FieldExpressionSyntax => new FieldAnswer(property, IsWhole: true),
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } own => FieldNamed(own.Name.Identifier.ValueText, property),
        IdentifierNameSyntax name => FieldNamed(name.Identifier.ValueText, property),
        _ => null,
    };

    private static FieldAnswer? OrAnother(FieldAnswer? answer) =>
        answer is { } found ? found with { IsWhole = found.IsWhole && IsAList(found.Field) } : null;

    /// <summary>Whether <paramref name="field"/> holds its items in a row, so a copy of them says all it holds.</summary>
    private static bool IsAList(ISymbol field) => IsThePlatforms(field.TypeHeld()) && field.TypeHeld() is IArrayTypeSymbol
        or INamedTypeSymbol { OriginalDefinition.MetadataName: "List`1" or "HashSet`1" or "SortedSet`1" or "IReadOnlyList`1" or "IList`1" };

    private static bool IsThePlatforms(ITypeSymbol? type) => type is IArrayTypeSymbol || type is INamedTypeSymbol named && BoundaryShape.IsPlatform(named);

    /// <summary>Whether a field's value answers a property as it is: the two of one type, a nullable's apart, or both objects,
    /// the property's type showing all the field's does.</summary>
    private static bool IsTheSame(ITypeSymbol? held, ITypeSymbol answered) => held is not null
        && (SymbolEqualityComparer.Default.Equals(held.UnwrapNullable(), answered.UnwrapNullable())
            || held is { IsReferenceType: true, SpecialType: not SpecialType.System_String } && answered is { IsReferenceType: true }
                && SaysAsMuch(held, answered, new(SymbolEqualityComparer.Default)));

    /// <summary>
    /// Whether the wire says as much of a value declared as <paramref name="answered"/> as of one declared as
    /// <paramref name="held"/>: <c>System.Text.Json</c> writes the members of the type a value is declared as, so
    /// <c>IReadOnlyList&lt;ILine&gt; Lines => _lines</c> says of each line what <c>ILine</c> shows. One declared as an
    /// <c>object</c> is written as what it is.
    /// </summary>
    private static bool SaysAsMuch(ITypeSymbol held, ITypeSymbol answered, HashSet<ITypeSymbol> asked)
    {
        if (SymbolEqualityComparer.Default.Equals(held, answered) || answered.SpecialType == SpecialType.System_Object || !asked.Add(held)) return true;
        if (held is INamedTypeSymbol named && IsWritten(named))
            return IsACollection(named) || answered is INamedTypeSymbol shown && Shown(shown) is var said
                && Shown(named).All(member => said.FirstOrDefault(one => one.Name == member.Name) is { } one && SaysAsMuch(member.Type, one.Type, asked));
        var items = ItemsOf(answered);
        // A list declared with no type for its items writes each as what it is.
        return items.Count == 0 || ItemsOf(held) is var kept && kept.Count == items.Count && kept.Zip(items).All(pair => SaysAsMuch(pair.First, pair.Second, asked));
    }

    /// <summary>The instance field, or the primary constructor's parameter, a property's body names so. A property the wire
    /// does not carry, whose getter is the compiler's, is a field by another name.</summary>
    private static FieldAnswer? FieldNamed(string name, IPropertySymbol property)
    {
        foreach (var at in ChainOf(property.ContainingType))
            if (at.GetMembers(name).FirstOrDefault() is { } member)
                return member is IFieldSymbol { IsStatic: false } || member is IPropertySymbol { IsStatic: false } own && !WireMember.IsWritten(own) && IsRead(own)
                    ? new FieldAnswer(member, IsWhole: true) : null;
        return property.ContainingType.PrimaryParameters().FirstOrDefault(parameter => parameter.Name == name) is { } captured
            ? new FieldAnswer(captured, IsWhole: true) : null;
    }

    /// <summary>Whether reading <paramref name="property"/> reads the store the compiler keeps for it, and runs nothing.</summary>
    private static bool IsRead(IPropertySymbol property) => PropertyStore.SlotOf(property.OriginalDefinition) is not null
        && property.OriginalDefinition.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<PropertyDeclarationSyntax>()
            .Any(declared => declared.AccessorList?.Accessors.Any(accessor => accessor is
                { RawKind: (int)SyntaxKind.GetAccessorDeclaration, Body: null, ExpressionBody: null }) == true);

    /// <summary>What a value of <paramref name="type"/>, a class of the source, keeps and does not show.</summary>
    public IReadOnlyList<HiddenMember> HiddenIn(INamedTypeSymbol type) =>
        _hidden.TryGetValue(type, out var known) ? known : _hidden[type] = ReadHidden(type);

    private List<HiddenMember> ReadHidden(INamedTypeSymbol type)
    {
        var shown = Shown(type);
        // Each field a property answers with, and the property where its answer falls short of the field.
        var behind = new Dictionary<ISymbol, IPropertySymbol?>(SymbolEqualityComparer.Default);
        foreach (var property in shown)
            if (FieldBehind(property) is { } answer && (answer.IsWhole || !behind.ContainsKey(answer.Field)))
                behind[answer.Field] = answer.IsWhole ? null : property;
        var alone = ClassTwin.AnsweredAlone(type);
        var hidden = new List<HiddenMember>();
        foreach (var at in ChainOf(type))
        {
            foreach (var field in at.GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsConst || IsALock(field)) continue;
                if (field.AssociatedSymbol is IPropertySymbol property)
                {
                    if (IsWorkedOutNearer(type, property)) continue;
                    if (!WireMember.IsWritten(property)) AddUnlessShown(property);
                    else if (!IsShown(property)) hidden.Add(new HiddenMember(property));
                }
                else if (field.AssociatedSymbol is { } made) hidden.Add(new HiddenMember(made));
                else if (!field.IsImplicitlyDeclared && !WireMember.IsWritten(field)) AddUnlessShown(field);
            }

            foreach (var parameter in CapturedBy(at)) AddUnlessShown(parameter);
        }

        return hidden;

        void AddUnlessShown(ISymbol kept)
        {
            if (!behind.TryGetValue(kept, out var through)) hidden.Add(new HiddenMember(kept));
            else if (through is not null) hidden.Add(new HiddenMember(kept, through));
        }

        // An override answers for the property it overrides, whose store its setter gives a value to, but for one with no
        // setter: the wire says what it answers, and nothing gives the store below it what the server's held.
        bool IsShown(IPropertySymbol property) => property.Type.TypeKind != TypeKind.Delegate
            && shown.FirstOrDefault(written => written.Name == property.Name) is { } answering
            && (SymbolEqualityComparer.Default.Equals(answering, property)
                || !alone.Contains(answering, SymbolEqualityComparer.Default) || FieldBehind(answering) is not null);
    }

    /// <summary>
    /// Whether a value of <paramref name="type"/> answers <paramref name="property"/>, one of a base's, with what a nearer
    /// class works out. The store the property keeps is read by nobody then: the getter that answers has none of its own, and
    /// no nearer class asks for the one below with <c>base</c>.
    /// </summary>
    private static bool IsWorkedOutNearer(INamedTypeSymbol type, IPropertySymbol property)
    {
        var nearer = ChainOf(type).TakeWhile(at => !SymbolEqualityComparer.Default.Equals(at, property.ContainingType)).ToList();
        var answering = nearer.SelectMany(at => at.GetMembers(property.Name)).OfType<IPropertySymbol>()
            .FirstOrDefault(own => own.GetMethod is not null && ClassTwin.Overridden(own).Contains(property, SymbolEqualityComparer.Default));
        return answering is not null && !ComponentChain.KeepsAStore(answering.OriginalDefinition)
            && answering.OriginalDefinition.ReadDeclarations().Any() && !nearer.Any(at => AsksBelow(at, property.Name));
    }

    /// <summary>Whether the code of <paramref name="type"/> asks for <paramref name="name"/> as its base has it.</summary>
    private static bool AsksBelow(INamedTypeSymbol type, string name) => type.OriginalDefinition.ReadDeclarations()
        .SelectMany(reference => reference.GetSyntax().DescendantNodes()).OfType<MemberAccessExpressionSyntax>()
        .Any(asked => asked.Expression is BaseExpressionSyntax && asked.Name.Identifier.ValueText == name);

    /// <summary>The primary constructor's parameters a member of the type reads, which the object then keeps.</summary>
    private static IEnumerable<ISymbol> CapturedBy(INamedTypeSymbol type) =>
        type.PrimaryParameters().Where(parameter => parameter.ReadDeclarations().Any(reference =>
            reference.GetSyntax() is ParameterSyntax { Parent.Parent: TypeDeclarationSyntax declaration } declared
            && declaration.HoldsParameter(declared, model: null)));

    /// <summary>Whether a field holds something to lock on: a <c>Lock</c>, or an object with nothing in it, made for that. An
    /// <c>object</c> the class is given is a value like any other.</summary>
    private bool IsALock(IFieldSymbol field) => field.IsReadOnly && (field.Type.ToDisplayString() == "System.Threading.Lock"
        || field.Type.SpecialType == SpecialType.System_Object
            && MemberStarts.Of(field.OriginalDefinition, field.OriginalDefinition.ContainingType.InstanceConstructors, compilation).ToList() is { Count: > 0 } starts
            && starts.All(start => start is BaseObjectCreationExpressionSyntax
                && compilation.ModelOf(start.SyntaxTree)?.GetTypeInfo(start).Type?.SpecialType == SpecialType.System_Object));

    /// <summary><paramref name="type"/> and the bases the build reads the source of, the type first.</summary>
    public static IEnumerable<INamedTypeSymbol> ChainOf(INamedTypeSymbol type)
    {
        for (var at = type; at is not null && at.Locations.Any(location => location.IsInSource); at = at.BaseType)
            yield return at;
    }

    /// <summary>Whether <paramref name="type"/> is the app's, and eqc reads its source, which says what its instances keep.</summary>
    private static bool IsWritten(INamedTypeSymbol type) =>
        type.Locations.Any(location => location.IsInSource) && !type.IsHostOnly() && !type.HasARuntimeTwin();
}
