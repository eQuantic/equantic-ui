using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The hydration spec for a type — the compile-time half of the TYPED BOUNDARY. The wire protocol
/// (EqJson) sends what JavaScript cannot represent natively as strings: a <c>long</c> as
/// "9007199254740993", a <c>decimal</c> as "0.1", the date/time family as ISO text. The compiler
/// KNOWS the C# type of every state field and every Server Action's return, so it writes that
/// knowledge down as a small JS literal — this class computes it — and the runtime's
/// <c>$eq.hydrate</c> coerces the value ONCE at the boundary, instead of every use site coercing
/// defensively.
/// <para>
/// The spec language mirrors <c>utils/hydrate.ts</c>: a tag (<c>'long'</c>, <c>'decimal'</c>,
/// <c>'single'</c>, <c>'dateTime'</c>…) for a compat scalar, <c>[spec]</c> for a list,
/// <c>{ dict: spec, key, byValue, sorted }</c> for a dictionary, <c>{ collection, of }</c> for a
/// collection the browser holds as its own class (a set, a queue…), <c>{ tuple: [spec, …] }</c> for a value
/// tuple and <c>{ pair: [key, value] }</c> for a <c>KeyValuePair</c>, and a bare class NAME for an
/// in-source record/struct, whose emitted twin carries its own <c>static $hydration</c>.
/// Null means IDENTITY: the JSON value is already what the runtime computes with, and no spec is
/// emitted at all — the common case stays clean. A dictionary is never that case: it crosses as a
/// JSON object and has to become the runtime's dictionary class.
/// </para>
/// </summary>
public static class HydrationSpec
{
    /// <summary>The JS spec literal for <paramref name="type"/>, or null when hydration is the
    /// identity. Record/struct names the spec references are added to <paramref name="referenced"/>
    /// so the caller can import their modules, and <paramref name="wrote"/> is told of each type of the
    /// source the spec writes by name, once for each time it writes it, for a caller that writes the spec
    /// into a module (#830). <paramref name="partsOf"/> writes what a dictionary is told of its key's text
    /// (<c>StringConversion.PairParts</c>), which only the converter of the module can write.</summary>
    public static string? Of(ITypeSymbol? type, ISet<string> referenced, ISet<string> runtime, Action<INamedTypeSymbol>? wrote = null,
        Func<ITypeSymbol, string?>? partsOf = null) =>
        Written(type, table => new References(referenced, runtime, wrote, table, PartsOf: partsOf));

    /// <summary>The spec with each class it describes written once. One that names itself calls the runtime
    /// (<see cref="NamesItself"/>), which the module that holds it imports.</summary>
    private static string? Written(ITypeSymbol? type, Func<SpecTable, References> referencedIn)
    {
        var table = new SpecTable();
        return Of(type, referencedIn(table), new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default)) is { } spec ? table.Written(spec) : null;
    }

    /// <summary>The spec of a value whose type arrives beside it (<see cref="HeldPositions"/>).</summary>
    private const string Held = "'held'";

    /// <summary>Whether a spec, or a map of them, calls <c>$eq</c>.</summary>
    internal static bool NamesItself(string spec) => spec.Contains(Eq.NestedSpec, StringComparison.Ordinal);

    /// <summary>
    /// What a component is told of a value it holds, or that its Server Action answers with, which says too how a plain
    /// class of the app's is made again (<see cref="ClassTwin"/>): on its twin where the browser runs its code, and as the
    /// data it is where nothing does, whose module the page then never loads. <paramref name="held"/> answers which
    /// (<see cref="HeldObjects.Runs"/>). Where a member holds an object already (<paramref name="isHeld"/>), that data is said
    /// to be data even with nothing in it to coerce: with no spec the object held would be kept, and given what arrived.
    /// </summary>
    internal static string? For(ITypeSymbol? type, ISet<string> referenced, ISet<string> runtime, Action<INamedTypeSymbol>? wrote,
        HeldObjects held, bool isHeld, Func<ITypeSymbol, string?> partsOf) =>
        Written(type, table => new References(referenced, runtime, wrote, table, held, isHeld, partsOf));

    /// <summary>Where the names a spec mentions come from: <c>InSource</c> are this compilation's
    /// own twins, sibling modules; <c>Runtime</c> are the vocabulary's, which only
    /// <c>@equantic/runtime</c> exports. A caller that imported a runtime twin from a sibling module
    /// emitted `import { Rect } from "./Rect"`, a module that exists nowhere. <c>Held</c> says of a plain
    /// class whether the browser runs its code, for a component's values, and is null elsewhere. <c>Table</c> keeps the spec
    /// of each class, which one that holds its own kind names, and is null for a record its own twin describes.</summary>
    private readonly record struct References(ISet<string> InSource, ISet<string> Runtime, Action<INamedTypeSymbol>? Wrote, SpecTable? Table,
        HeldObjects? Held = null, bool IsHeld = false, Func<ITypeSymbol, string?>? PartsOf = null);

    private static string? Of(ITypeSymbol? type, References referenced, HashSet<INamedTypeSymbol> visiting)
    {
        type = type.UnwrapNullable();
        // What nothing says the type of, the server says beside the value (#3165). A type parameter's is said where a component holds it:
        // a record's own map is one for every closing, and its values are described where it is closed.
        if (HeldTypes.IsHeld(type)) return type is ITypeParameterSymbol && referenced.Held is null ? null : Held;
        switch (type?.SpecialType)
        {
            case null:
                return null;
            case SpecialType.System_Decimal:
                return "'decimal'";
            case SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr:
                return "'long'";
            // A float arrives as the shortest text that names the SINGLE, which JavaScript parses
            // as the nearest double — a different number until it is rounded back (SinglePrecision).
            case SpecialType.System_Single:
                return "'single'";
            // A string is IEnumerable<char> to the walk below, and already itself on the wire.
            case SpecialType.System_String:
                return null;
        }

        // A 64-bit [Flags] enum crosses as its digits, as a long does, and is held as a BigInt (#551): it
        // arrived as text. A 32-bit one arrives as the number the browser holds. Any other enum arrives as a
        // member's camelCase name, which the browser holds, or, for a value no member names, as its digits,
        // where the browser holds a number, or a BigInt for one over a long (#1238).
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
            return EnumTag(enumType, flagsNarrow: null);

        // A rectangular array crosses as its lengths and its elements (EqJson), and is rebuilt as its class (#2651).
        if (type is IArrayTypeSymbol { Rank: > 1 } rectangular)
            return $"{{ rectangular: {Of(rectangular.ElementType, referenced, visiting) ?? "null"} }}";
        if (type is IArrayTypeSymbol array)
            return List(array.ElementType, referenced, visiting);

        if (type is not INamedTypeSymbol named) return null;

        if (Scalar(named) is { } scalar) return scalar;

        // A dictionary before the enumerable walk — it IS IEnumerable<KeyValuePair<,>>, but it
        // crosses as a JSON object, which always has to become the runtime's dictionary class. Only
        // the dictionaries the lowering treats as that class: another shape that implements
        // IDictionary (ReadOnlyDictionary, ConcurrentDictionary, ImmutableDictionary) is read by a
        // plain index, which a Dictionary instance answers with undefined (found in review, #443).
        if (named.IsDictionary())
            return DictionarySpec(named, named.TypeArguments[0], named.TypeArguments[1], referenced, visiting);

        // A collection the browser holds as one of its OWN classes crosses as the array the server
        // writes, which always has to become that class, as a dictionary's object does: a HashSet is
        // the runtime's set (HashSetStrategy), and a SortedSet, a Queue, a Stack and a LinkedList the
        // runtime's too. It crossed as the array, which no read of a set answers (#516). The names are
        // BoundaryShape's, which the generator's projection reads too.
        if (BoundaryShape.CollectionClass(named) is { } collection)
        {
            // A sorted set orders as its element type does (ValueOrdering), and a set finds its
            // elements as its element type's default comparer does (ElementEquality), as one eqc
            // builds does: a set of dates rebuilt from the server answered Contains false (#531).
            var order = collection == "sortedSet" && ValueOrdering.OfACollection(named.TypeArguments[0]) is { } ordering
                ? $", order: {ordering}"
                : collection == "set" && ElementEquality.Of(named.TypeArguments[0]) is { } equality
                    ? $", byValue: {equality}"
                    : "";
            return $"{{ collection: '{collection}', of: {Of(named.TypeArguments[0], referenced, visiting) ?? "null"}{order} }}";
        }

        // Any other dictionary enumerates pairs too, and crosses as the JSON object its code reads by a plain index: no list.
        if (named.AllInterfaces.Any(implemented => implemented.IsDictionary())) return null;

        if (ElementType(named) is { } element)
            return List(element, referenced, visiting);

        // An IEnumerable that says nothing of its items holds each as an object.
        if (HeldTypes.HoldsAnything(named)) return $"[{Held}]";

        // A TUPLE crosses as an ARRAY, positionally — it has no twin to name, and naming it
        // `ValueTuple` (its symbol name) emitted a reference to a class that exists nowhere. A pair crosses as the
        // array of its key and its value, and is made the runtime's own, which the browser reads by both names, so
        // it is described even where neither half has anything to coerce (#3110).
        if (Positions(named) is { } positions)
        {
            var parts = positions.Select(position => Of(position, referenced, visiting)).ToList();
            return !named.IsTupleType || parts.Any(part => part is not null)
                ? $"{{ {(named.IsTupleType ? "tuple" : "pair")}: [{string.Join(", ", parts.Select(part => part ?? "null"))}] }}"
                : null;
        }

        // An IN-SOURCE record or struct has an emitted twin (a class, a prototype, methods), and it
        // appears in the spec by NAME whenever it crosses, so the value is rebuilt on that
        // prototype; the twin's own `static $hydration` says which members coerce. It was named
        // only when a member needed coercion, so `record Notice(string Text)` arrived as the plain
        // object JSON made of it: no method, no `equals`, no `with`, on a Server Action's result
        // and on a topic's payload alike (#647).
        if (IsEmittedValueType(named) && !named.IsHostOnly())
        {
            referenced.InSource.Add(named.TwinTypeName());
            // A CONSTRUCTED generic record shares its twin with the open declaration, whose
            // `$hydration` cannot know what T is: `Box<long>`'s value arrived as the text the wire
            // writes. Its own members, T substituted, describe it on that twin. A record that holds
            // itself is described once, and below that by its twin's own map. So is one that holds a plain class the
            // browser runs the code of, which the record's own map, written without a component to ask, cannot say.
            var described = !SymbolEqualityComparer.Default.Equals(named, named.OriginalDefinition) || HoldsAClassThatRuns(named, referenced)
                ? Described(named, referenced.Held is null ? referenced with { Table = null } : referenced, visiting, () =>
                {
                    referenced.Wrote?.Invoke(named);
                    // What it was built as travels in the spec: the wire says nothing of it (#687).
                    var closed = Strategies.Expressions.ObjectCreationStrategy.ClosureOf(named) is { } typeArguments
                        ? $", closed: '{typeArguments}'"
                        : "";
                    return $"{{ of: {named.TwinTypeName()}, members: {MemberMap(MemberEntries(named, referenced, visiting))}{closed} }}";
                })
                : null;
            if (described is not null) return described;
            referenced.Wrote?.Invoke(named);
            return named.TwinTypeName();
        }

        // Where no component says what the browser runs of it, in a record's own map or a topic's payload, it is the data the
        // wire wrote all the same, whose long is no text (#2922).
        if (OwnState.IsAClassOfTheSource(named) && (referenced.Held is not null || IsAPlainClass(named)) || referenced.Held is not null && OwnState.IsUnnamed(named))
            return Described(named, referenced, visiting, () => ClassSpec(named, referenced.Held?.Runs(named) == true, referenced, visiting));

        // A type the runtime ships no export for is fenced (EQ2010) wherever a component names it,
        // and a map that described it would put its name, or its members', in the emitted module.
        if (named.IsHostOnly()) return null;

        // A vocabulary type that HOLDS ITSELF (a ThemeColor laid over a ThemeColor, #2568) cannot be described member by member:
        // the spec that reached its own type again would be cut where it began, and the colour it held arrived as the plain
        // object the wire wrote, its token and its opacity as the text of one. Its twin is named instead, and the twin's own
        // `static $hydration` says which members coerce, as an in-source record's does, down as many levels as the value nests.
        if (named.IsRuntimeProvided() && !named.TwinIsData() && named.TypeKind != TypeKind.Interface && !named.IsAbstract
            && DataMembers(named, named).Any(member => SymbolEqualityComparer.Default.Equals(member.Type.UnwrapNullable(), named)))
        {
            referenced.Runtime.Add(named.Name);
            return named.Name;
        }

        // A vocabulary twin that revives what it receives of a type argument (ServerTopic<T>, #291)
        // is rebuilt on its prototype WITH the arguments' specs, which eqc hands its constructor where
        // the browser builds it. One that crossed the wire instead, a Server Action's result or a
        // page's state, arrived as the plain object EqJson wrote, and handed every payload through
        // unrevived.
        if (named.IsRuntimeProvided() && !named.TwinIsData() && named.HydratedTypeArguments() is { Count: > 0 } arguments)
            return TypedTwinSpec(named, arguments, referenced, visiting);

        // A CLOSED vocabulary hierarchy reached by its base (an OpacityGradient, a Pattern) crosses as the KIND it
        // is, which the base declares as an enum member and the wire carries as data, never as a type: the base's
        // twin says which twin a payload's kind is ($kindOf), and each kind is described here by its own members, so
        // the value is rebuilt on its own twin. Described by the base alone, it was rebuilt on the abstract twin with
        // no kind, and a mask held in a page's state threw where its CSS is written (#1938).
        if (named.IsAbstract && named.IsRuntimeProvided() && !named.TwinIsData() && DeclaresItsKind(named))
        {
            // A hierarchy that holds its own base (a LayeredBrush holds brushes, #2528) cannot be described kind by
            // kind: the spec that reached the base again would be cut where it began. The base's twin is named, and
            // rebuilds each payload on the twin of its kind, whose own `static $hydration` says which members coerce.
            if (HoldsItsBase(named))
            {
                referenced.Runtime.Add(named.Name);
                return named.Name;
            }
            if (!visiting.Add(named)) return null;
            try
            {
                if (KindsSpec(named, referenced, visiting) is { } kinds) return kinds;
            }
            finally
            {
                visiting.Remove(named);
            }
        }

        // A data type from a REFERENCED assembly has no twin to name — a page library's domain
        // record is the ordinary case — but the model still knows its members, so the boundary
        // stays typed STRUCTURALLY: `{ members: { downloads: 'long' } }` coerces the named members
        // onto a copy of the plain object, no prototype involved. Without this, a foreign record's long crossed as the
        // string EqJson wrote and met BigInt arithmetic in the browser — on a page the build had
        // accepted and the server had rendered perfectly.
        //
        // Outside System/Microsoft only: the BCL's data shapes are either scalars handled above or
        // types whose members are not payload.
        if (!named.Locations.Any(location => location.IsInSource)
            && !BoundaryShape.IsPlatform(named)
            && Enter(named, visiting))
        {
            // A recursion STACK, not a memo: the mark exists so a self-referential foreign type
            // cannot recurse forever, and it comes off on the way out — left on, the SECOND field
            // of the same foreign record silently got no spec at all.
            try
            {
                // A data twin's export is a companion of functions, never a prototype to build on, and an interface
                // or a shape has no twin at all: the runtime exports no value of its name to build on.
                return MembersSpec(named, referenced, visiting,
                    twin: named.IsRuntimeProvided() && !named.TwinIsData() && !named.IsAShape() && named.TypeKind != TypeKind.Interface
                        ? named.Name
                        : null);
            }
            finally
            {
                visiting.Remove(named);
            }
        }

        return null;
    }

    private static bool HoldsAClassThatRuns(INamedTypeSymbol named, References referenced) => referenced.Held is { } held
        && OwnState.ReachedBy(named).Any(type => OwnState.IsAClassOfTheSource(type) && held.Runs(type));

    /// <summary>Whether a class stands on no other but those of the source, or on one that gives it nothing
    /// (<see cref="TwinBase.GivesNothing"/>): a component, or an exception, is no data.</summary>
    private static bool IsAPlainClass(INamedTypeSymbol named) => OwnState.ChainOf(named).Last().BaseType is { } of
        && (of.SpecialType == SpecialType.System_Object || TwinBase.GivesNothing(of));

    /// <summary>
    /// <c>{ of: Order, own: true, with: ['id'], members: { … }, stores: { lines: '_lines' } }</c>: a plain class's value, which
    /// the object the browser holds stays, given each member that arrived, or the field it answers with where <c>stores</c>
    /// names one, and nothing where it names <c>null</c>. Where it holds none, one is made by its constructor from the
    /// members <c>with</c> names. <c>own</c> with no <c>of</c> where nothing says which class to make: an interface's, an
    /// abstract class's. <c>{ members: { … } }</c>, which is the data the wire wrote, where the browser runs none of its code.
    /// </summary>
    private static string? ClassSpec(INamedTypeSymbol named, bool runs, References referenced, HashSet<INamedTypeSymbol> visiting)
    {
        var hasStores = runs || referenced.IsHeld;
        var shown = ShownBy(named).ToList();
        // The server writes what a member of the component holds as the class it is, which may show more than this one.
        if (referenced.Held is { } held)
            foreach (var member in held.Below(named).SelectMany(ShownBy))
                if (!shown.Any(known => known.Key == member.Key)) shown.Add(member);
        var nothing = shown.Where(member => member.IsAlone || hasStores && IsACollectionThatRuns(member.Type, referenced)).Select(member => member.Key).ToHashSet(StringComparer.Ordinal);
        var members = MemberMap(shown
            .Where(member => !nothing.Contains(member.Key) && !member.IsTheApps)
            .Select(member => (member.Key, Spec: Of(member.Store?.Type ?? member.Type, referenced, visiting)))
            .Where(member => member.Spec is not null)
            .Select(member => $"{member.Key}: {member.Spec}").ToList());
        var stores = shown.Where(member => member.Store is not null && !nothing.Contains(member.Key)).Select(member => $"{member.Key}: '{member.Store!.Value.Slot}'")
            .Concat(shown.Where(member => nothing.Contains(member.Key)).Select(member => $"{member.Key}: null")).ToList();
        var given = stores.Count > 0 ? $", stores: {MemberMap(stores)}" : "";
        if (!runs) return members == "{}" && !referenced.IsHeld ? null : $"{{ members: {members}{given} }}";
        if (OwnState.IsUnnamed(named)) return $"{{ own: true, members: {members}{given} }}";

        referenced.InSource.Add(named.TwinTypeName());
        referenced.Wrote?.Invoke(named);
        var with = ClassTwin.ConstructorOf(named)?.Parameters.Select(parameter => ClassTwin.MemberOf(parameter, named)!.Name.ToCamelCase()).ToList() is { } taken
            && !taken.Any(nothing.Contains) ? $", with: [{string.Join(", ", taken.Select(name => $"'{name}'"))}]" : "";
        var closed = Strategies.Expressions.ObjectCreationStrategy.ClosureOf(named) is { } typeArguments ? $", closed: '{typeArguments}'" : "";
        return $"{{ of: {named.TwinTypeName()}, own: true{with}, members: {members}{given}{closed} }}";

        IEnumerable<(string Key, ITypeSymbol Type, (string Slot, ITypeSymbol Type)? Store, bool IsAlone, bool IsTheApps)> ShownBy(INamedTypeSymbol type)
        {
            var alone = runs ? ClassTwin.AnsweredAlone(type) : [];
            return OwnState.Shown(type).Select(property => (Key: property.Name.ToCamelCase(), property.Type, Store: hasStores ? ClassTwin.StoreOf(property) : null, Property: property))
                .Select(member => (member.Key, member.Type, member.Store, IsAlone: member.Store is null && alone.Contains(member.Property, SymbolEqualityComparer.Default),
                    IsTheApps: IsTheApps(member.Property, member.Type)))
                .Concat(OwnState.ShownFields(type).Select(field => (Key: field.Name.ToCamelCase(), field.Type, Store: hasStores ? ClassTwin.StoreOf(field) : null, IsAlone: false,
                    IsTheApps: IsTheApps(field, field.Type))));
        }
    }

    /// <summary>Whether a member holds a collection of the app's own whose code the browser runs, itself or in a list: it
    /// crosses as the items it has, which nothing makes one of, so the object keeps its own.</summary>
    private static bool IsACollectionThatRuns(ITypeSymbol type, References referenced) =>
        referenced.Held is { } held && OwnState.CollectionsIn(type).Any(held.Runs);

    /// <summary>
    /// The spec <paramref name="describe"/> writes for a type, or the name the table keeps it under, each class once however
    /// many members hold it. Null where the walk is in the type already and there is no table, and where it has gone as deep as it goes (<see cref="Enter"/>).
    /// </summary>
    private static string? Described(INamedTypeSymbol named, References referenced, HashSet<INamedTypeSymbol> visiting, Func<string?> describe)
    {
        if (referenced.Table is { } table && table.Knows(named, out var known)) return known;
        if (!Enter(named, visiting)) return null;
        try
        {
            return referenced.Table is { } specs ? specs.Add(named, describe) : describe();
        }
        finally
        {
            visiting.Remove(named);
        }
    }

    /// <summary>Whether the walk goes into <paramref name="named"/>'s members: not where it is there already, and not where
    /// a generic type holds itself with a longer argument each time (<c>Tree&lt;T&gt;</c> with a
    /// <c>Tree&lt;List&lt;T&gt;&gt;</c>), which is never there already and has no end. A value nested that deep is
    /// described as far as this, where the walk overflowed the stack and took the build with it.</summary>
    private static bool Enter(INamedTypeSymbol named, HashSet<INamedTypeSymbol> visiting) =>
        visiting.Count(one => SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, named.OriginalDefinition)) < OwnState.Deepest
        && visiting.Add(named);

    /// <summary>Whether an abstract base names the kind of each of its types as data: a public abstract property of
    /// an enum type, which every kind answers and EqJson writes, as <c>OpacityGradient.GradientKind</c> does. An
    /// abstract type under such a base (<c>Gradient</c> under <c>Brush</c>) names them too.</summary>
    private static bool DeclaresItsKind(INamedTypeSymbol named)
    {
        for (var type = named; type is { IsAbstract: true } && type.IsRuntimeProvided(); type = type.BaseType)
            if (type.GetMembers().OfType<IPropertySymbol>().Any(property => property is
                { IsAbstract: true, IsStatic: false, DeclaredAccessibility: Accessibility.Public, Type.TypeKind: TypeKind.Enum }))
                return true;
        return false;
    }

    /// <summary>Whether a type of the hierarchy holds the base itself, or a list of it, as
    /// <c>LayeredBrush.Layers</c> does.</summary>
    private static bool HoldsItsBase(INamedTypeSymbol root) =>
        root.ContainingAssembly.GlobalNamespace.TypesWithin()
            .Where(type => DerivesFrom(type, root))
            .SelectMany(type => type.GetMembers().OfType<IPropertySymbol>())
            .Where(property => property is { IsStatic: false, DeclaredAccessibility: Accessibility.Public })
            .Any(property => property.Type.UnwrapNullable() is INamedTypeSymbol held
                && (SymbolEqualityComparer.Default.Equals(held, root)
                    || SymbolEqualityComparer.Default.Equals(ElementType(held)?.UnwrapNullable(), root)));

    /// <summary>
    /// <c>{ of: Base, members: { … }, kinds: [{ of: Kind, members: { … } }, …] }</c>: every concrete type of the base's
    /// own assembly that derives from it, each on its own twin with its members and its bases' coerced, in the order
    /// of their names. Null when the assembly declares none.
    /// </summary>
    private static string? KindsSpec(INamedTypeSymbol named, References referenced, HashSet<INamedTypeSymbol> visiting)
    {
        var kinds = named.ContainingAssembly.GlobalNamespace.TypesWithin()
            .Where(type => type is { IsAbstract: false, TypeKind: TypeKind.Class } && DerivesFrom(type, named)
                && type.IsRuntimeProvided() && !type.IsHostOnly())
            .OrderBy(type => type.Name, System.StringComparer.Ordinal)
            .ToList();
        if (kinds.Count == 0) return null;
        referenced.Runtime.Add(named.Name);
        var cases = kinds.Select(kind =>
        {
            referenced.Runtime.Add(kind.Name);
            return $"{{ of: {kind.Name}, members: {MemberMap(MemberEntries(kind, referenced, visiting))} }}";
        });
        return $"{{ of: {named.Name}, members: {MemberMap(MemberEntries(named, referenced, visiting))}, "
            + $"kinds: [{string.Join(", ", cases)}] }}";
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol root)
    {
        for (var at = type.BaseType; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, root)) return true;
        return false;
    }

    /// <summary>The structural member map for a type from a referenced assembly, or null when it has no
    /// twin and no member needs coercion. Names are camelCased exactly as EqJson writes them. A type the
    /// RUNTIME ships (a vocabulary value type such as <c>Rect</c>) names its twin as <c>of</c>, so
    /// the copy is built on that prototype: a structural copy alone arrived as a plain object, and
    /// a Rect in a payload lost its getters and methods, which is what the typed boundary replaced
    /// when its floats started to hydrate.</summary>
    private static string? MembersSpec(INamedTypeSymbol named, References referenced, HashSet<INamedTypeSymbol> visiting,
        string? twin)
    {
        var entries = MemberEntries(named, referenced, visiting);
        // A twin is named even when no member needs coercion: the value is rebuilt on its prototype, as an in-source
        // record always is (#647). A plain copy of a plain object is the identity, so a type with no twin needs none.
        if (twin is null) return entries.Count == 0 ? null : $"{{ members: {MemberMap(entries)} }}";
        referenced.Runtime.Add(twin);
        return $"{{ of: {twin}, members: {MemberMap(entries)} }}";
    }

    /// <summary>The <c>name: spec</c> entries of the members that need coercion, named as EqJson writes them: the
    /// type's own and those it inherits from bases outside the platform, as EqJson writes them too. A kind held as
    /// itself lost the members its base declares (<c>RadialOpacityGradient</c>'s <c>Stops</c>, #1938).</summary>
    private static List<string> MemberEntries(INamedTypeSymbol named, References referenced, HashSet<INamedTypeSymbol> visiting) =>
        MemberEntries(named, type => Of(type, referenced, visiting));

    /// <summary>The same entries, each member's type described by <paramref name="describe"/>.</summary>
    private static List<string> MemberEntries(INamedTypeSymbol named, Func<ITypeSymbol, string?> describe)
    {
        var members = new List<(string Name, ITypeSymbol Type)>();
        for (var type = named; type is not null && !BoundaryShape.IsPlatform(type); type = type.BaseType)
            members.AddRange(DataMembers(type, named).Where(member => !members.Any(known => known.Name == member.Name)));
        return members
            .Select(member => (member.Name, Spec: describe(member.Type)))
            .Where(member => member.Spec is not null)
            .Select(member => $"{member.Name.ToCamelCase()}: {member.Spec}")
            .ToList();
    }

    /// <summary>
    /// <c>{ of: Twin, members: { … }, typeArguments: [ … ] }</c>: a vocabulary twin rebuilt on its
    /// prototype, its members coerced as any twin's are, and the specs of the type arguments it
    /// revives (<c>[HydratesTypeArgument]</c>), in their parameters' order, null where one needs no
    /// revival. The twin names the members that hold them (<c>$typeArguments</c>).
    /// </summary>
    private static string TypedTwinSpec(INamedTypeSymbol named, IReadOnlyList<ITypeSymbol> arguments, References referenced,
        HashSet<INamedTypeSymbol> visiting)
    {
        var members = MemberEntries(named, referenced, visiting);
        var typeArguments = arguments.Select(argument => Of(argument, referenced, visiting) ?? "null");
        referenced.Runtime.Add(named.Name);
        return $"{{ of: {named.Name}, members: {MemberMap(members)}, typeArguments: [{string.Join(", ", typeArguments)}] }}";
    }

    /// <summary>The <c>{ name: spec, … }</c> map a <c>{ of, members }</c> spec carries, <c>{}</c> when empty.</summary>
    private static string MemberMap(List<string> entries) =>
        entries.Count == 0 ? "{}" : $"{{ {string.Join(", ", entries)} }}";

    /// <summary>The date/time compat scalars, by their one full name each.</summary>
    private static string? Scalar(INamedTypeSymbol named) => named.ToDisplayString() switch
    {
        "System.DateTime" => "'dateTime'",
        "System.TimeSpan" => "'timeSpan'",
        "System.DateOnly" => "'dateOnly'",
        "System.TimeOnly" => "'timeOnly'",
        "System.DateTimeOffset" => "'dateTimeOffset'",
        _ => null,
    };

    private static string? List(ITypeSymbol element, References referenced, HashSet<INamedTypeSymbol> visiting) =>
        Of(element, referenced, visiting) is { } inner ? $"[{inner}]" : null;

    /// <summary>
    /// <c>{ dict: values, key: tag, byValue: …, sorted: 'dictionary' | 'list', order: …, parts: … }</c>: how each value hydrates
    /// (null when it arrives as it is), how a property name becomes the key, and which class holds the
    /// entries — a sorted one's own, in its key type's order (<see cref="ValueOrdering"/>), or the
    /// runtime's <c>Dictionary</c>, finding its keys by value
    /// or by their own equality where the key type's default comparer does
    /// (<see cref="ElementEquality"/>).
    /// </summary>
    private static string DictionarySpec(INamedTypeSymbol dictionary, ITypeSymbol key, ITypeSymbol value,
        References referenced, HashSet<INamedTypeSymbol> visiting)
    {
        var parts = new List<string> { $"dict: {Of(value, referenced, visiting) ?? "null"}" };
        // A key is a value like any other: a record or a struct on its twin, or it equals no key built here (#706).
        if (KeyTag(key) is { } tag) parts.Add($"key: {tag}");
        else if (Of(key, referenced, visiting) is { } keySpec) parts.Add($"keyOf: {keySpec}");
        if (dictionary.DictionaryFactory() is Eq.SortedDictionary or Eq.SortedList)
        {
            // Which of the two: a SortedList refuses a key already there in its own words.
            parts.Add(dictionary.DictionaryFactory() == Eq.SortedList ? "sorted: 'list'" : "sorted: 'dictionary'");
            if (ValueOrdering.OfACollection(key) is { } ordering) parts.Add($"order: {ordering}");
        }
        else if (ElementEquality.Of(key) is { } equality) parts.Add($"byValue: {equality}");
        if (referenced.PartsOf?.Invoke(dictionary) is { } written) parts.Add($"parts: {written}");
        return $"{{ {string.Join(", ", parts)} }}";
    }

    /// <summary>
    /// How an enum's value comes back from what EqJson wrote: a <c>[Flags]</c> one's number, a 64-bit one's
    /// as a long's digits, and <paramref name="flagsNarrow"/> for a narrower one (nothing for a value, which
    /// is a JSON number, and a number for a key, which is its text); any other enum's member name as itself,
    /// and a value no member names from its digits to the number the browser holds, or the BigInt of one
    /// over a long (#1238).
    /// </summary>
    private static string? EnumTag(INamedTypeSymbol enumType, string? flagsNarrow) =>
        enumType.IsFlagsEnum()
            ? Strategies.Types.EnumShape.IsWide(enumType) ? "'long'" : flagsNarrow
            : Strategies.Types.EnumShape.IsWide(enumType) ? "'enumLong'" : "'enum'";

    /// <summary>
    /// How the property name System.Text.Json writes for a key of this type becomes the key (a
    /// <c>HydrationKey</c> of <c>utils/hydrate.ts</c>): a number, a bool, or a compat scalar by its tag.
    /// Null where the name IS the key: a string, a char, a <c>Guid</c>. A <c>[Flags]</c> enum's key is its
    /// number's text (EqJson), and a number here (#442), a 64-bit one's a BigInt, as a long's key is (#551);
    /// any other enum's is its member's camelCase name, or a value no member names as its digits
    /// (<see cref="EnumTag"/>).
    /// </summary>
    private static string? KeyTag(ITypeSymbol key)
    {
        var type = key.UnwrapNullable() ?? key;
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
            return EnumTag(enumType, flagsNarrow: "'number'");
        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
                return "'bool'";
            case SpecialType.System_Decimal:
                return "'decimal'";
            case SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr:
                return "'long'";
            case SpecialType.System_Single:
                return "'single'";
            case SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16
                or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32
                or SpecialType.System_Double:
                return "'number'";
        }
        return type is INamedTypeSymbol named ? Scalar(named) : null;
    }

    /// <summary>What a type that crosses as an array of its items holds at each place (<c>EqJson.Positions</c>, on the
    /// server's side): a value tuple's elements, the ones past the seventh included, or a pair's key and value.</summary>
    private static IEnumerable<ITypeSymbol>? Positions(INamedTypeSymbol named) =>
        named.IsTupleType ? named.TupleElements.Select(element => element.Type)
        : BoundaryShape.IsPair(named) ? named.TypeArguments
        : null;

    /// <summary>The element type of an enumerable — itself or any interface it implements
    /// constructed from <c>IEnumerable&lt;T&gt;</c>.</summary>
    private static ITypeSymbol? ElementType(INamedTypeSymbol named) =>
        SelfAndInterfaces(named)
            .FirstOrDefault(i => i.Arity == 1 && IsSystemCollection(i)
                && i.OriginalDefinition.MetadataName == "IEnumerable`1")
            ?.TypeArguments[0];

    private static IEnumerable<INamedTypeSymbol> SelfAndInterfaces(INamedTypeSymbol named) =>
        new[] { named }.Concat(named.AllInterfaces);

    private static bool IsSystemCollection(INamedTypeSymbol named) =>
        named.OriginalDefinition.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic";

    /// <summary>Whether this type's twin is an emitted class with value semantics — the set
    /// <c>RecordTypeEmitter</c> handles: an in-source record, or an in-source struct.</summary>
    private static bool IsEmittedValueType(INamedTypeSymbol named) =>
        named.Locations.Any(location => location.IsInSource)
        && (named.IsRecord || named.TypeKind == TypeKind.Struct);

    /// <summary>The members a twin carries as DATA — public instance settable properties
    /// (positional record parameters included), get-only ones that hold what the value was built with
    /// (<see cref="StoredPropertyExtensions.HoldsWhatItWasBuiltWith"/>), and fields. A get-only computed property is a
    /// method on the twin, never a payload slot. Left out, a vocabulary value built in its constructor
    /// (<c>RadialOpacityGradient</c>, <c>RadialExtent</c>, <c>DrawingPattern</c>) crossed with every member as the
    /// plain JSON the wire wrote, and one held as itself, not by its base, named no twin at all (#1938). A get-only
    /// member is matched to the constructor of <paramref name="builtAs"/>, the type the value is built as, which may
    /// inherit it from <paramref name="named"/> (#2073).</summary>
    private static IEnumerable<(string Name, ITypeSymbol Type)> DataMembers(INamedTypeSymbol named, INamedTypeSymbol builtAs) =>
        named.GetMembers().Where(m => m is { DeclaredAccessibility: Accessibility.Public, IsStatic: false })
            .Select(m => m switch
            {
                IPropertySymbol { IsIndexer: false } property when property.IsStored(builtAs) && !IsTheApps(property, property.Type) => (property.Name, property.Type),
                IFieldSymbol { IsImplicitlyDeclared: false } field when !IsTheApps(field, field.Type) => (field.Name, field.Type),
                _ => default((string, ITypeSymbol)?),
            })
            .OfType<(string, ITypeSymbol)>();

    /// <summary>Whether a <c>[JsonConverter]</c> on <paramref name="member"/> writes what its type says nothing of: the data the app
    /// says it is, in which the server writes the type of nothing (#3165).</summary>
    private static bool IsTheApps(ISymbol member, ITypeSymbol type) => member.GetAttributes().Any(ActionParameters.IsAConverter) && HeldTypes.Reaches(type);

    /// <summary>
    /// The member map for a record/struct twin — <c>{ id: 'long', price: Money }</c> with the twin's camelCased member
    /// names, its bases' members included — or null when the twin needs none of its own. <paramref name="wrote"/> is told
    /// of what it writes, as <see cref="Of(ITypeSymbol?, ISet{string}, ISet{string}, Action{INamedTypeSymbol}?, Func{ITypeSymbol, string?}?)"/> tells it.
    /// <para>
    /// The map is a static of the twin, and a derived twin's own hides its base's, so it names every member the value holds:
    /// written with the members the type declares alone, a <c>Priced(decimal Discount)</c> over an <c>Entry(long Id)</c>
    /// arrived with its id as the text the wire writes (#2980). A derived twin whose members are its base's is written none
    /// and inherits the one map. A base that is a constructed generic describes its members with the arguments the derived
    /// type gave it, which its own twin's map, written once for every <c>T</c>, cannot.
    /// </para>
    /// </summary>
    public static string? Members(INamedTypeSymbol type, ISet<string> referenced, ISet<string> runtime, Action<INamedTypeSymbol>? wrote = null,
        Func<ITypeSymbol, string?>? partsOf = null)
    {
        var inherited = type.BaseType is { } parent && RecordTypeEmitter.EmitsTwin(parent.OriginalDefinition)
            ? Entries(parent.OriginalDefinition, new HashSet<string>(), new HashSet<string>())
            : [];
        if (Entries(type, new HashSet<string>(), new HashSet<string>()).SequenceEqual(inherited)) return null;
        return MemberMap(Entries(type, referenced, runtime, wrote, partsOf));
    }

    /// <summary>The entries of a twin's own map, where each member is a value of its own, described as one is
    /// (<see cref="Of(ITypeSymbol?, ISet{string}, ISet{string}, Action{INamedTypeSymbol}?, Func{ITypeSymbol, string?}?)"/>).</summary>
    private static List<string> Entries(INamedTypeSymbol type, ISet<string> referenced, ISet<string> runtime, Action<INamedTypeSymbol>? wrote = null,
        Func<ITypeSymbol, string?>? partsOf = null) =>
        MemberEntries(type, member => Of(member, referenced, runtime, wrote, partsOf));
}
