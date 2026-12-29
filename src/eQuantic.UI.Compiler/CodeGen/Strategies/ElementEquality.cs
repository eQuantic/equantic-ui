using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// How .NET's <c>EqualityComparer&lt;T&gt;.Default</c> finds two values of a type equal, written as the
/// runtime's <c>KeyEquality</c> (<c>utils/key-equality.ts</c>): null for IDENTITY (SameValueZero: a
/// number with NaN equal to NaN, a string, a char, a bool, a long, an enum, a Guid, an array, a
/// delegate), <c>true</c> for VALUE (<c>$eq.equals</c>: a record, a struct, a decimal, a date, and a
/// tuple, an anonymous type or a pair whose members all compare so), <c>'own'</c> where the type does not
/// decide (<c>object</c>, an interface a tuple implements), <c>'gen'</c> for a type parameter, whose value's
/// own <c>IEquatable&lt;T&gt;</c> .NET settles at run time, <c>'item'</c> for a class and an interface no tuple
/// implements, whose value is found by reference or by its own <c>Equals</c> and never by its members (a
/// <c>List&lt;int&gt;</c> is an array on the web, and two lists of the same items were one key), the typed
/// <c>Equals</c> of the app's own for a type that answers <c>IEquatable&lt;T&gt;</c> over itself
/// (<c>$eq.collections.equatable</c>), and a comparison GENERATED from the member
/// types for a tuple, an anonymous type or a pair with a member <c>$eq.equals</c> would compare otherwise.
/// <para>
/// ONE decision for every search the comparer decides in .NET: a dictionary's keys and its
/// <c>ContainsValue</c>, a set's elements, a list's and an array's <c>IndexOf</c>, <c>LastIndexOf</c>,
/// <c>Contains</c> and <c>Remove</c>, and LINQ's <c>Contains</c>. The list read its comparison from
/// <c>IsStructuralValueType</c> and the dictionary from the key type's table, and the two disagreed
/// about one value (#425).
/// </para>
/// <para>
/// A tuple is the reason for the generated form: its <c>Equals</c> compares each element with that
/// element type's own comparer, so an array element by REFERENCE, and <c>$eq.equals</c> walks an array
/// element by element: <c>list.Contains((new[] { 1 }, 1))</c> answered true over a list holding another
/// array of 1. A tuple is an array here, so only its static type can say which of its members are
/// arrays.
/// </para>
/// </summary>
internal static class ElementEquality
{
    /// <summary>The runtime's <c>KeyEquality</c> for a value of <paramref name="type"/>, as the
    /// JavaScript that writes it; null for identity, which every runtime helper takes by default.</summary>
    internal static string? Of(ITypeSymbol? type) => Describe(type).Equality;

    /// <summary>
    /// JavaScript asking whether two values of <paramref name="type"/> are equal as
    /// <c>EqualityComparer&lt;T&gt;.Default.Equals</c> answers it: <c>$eq.equals</c> where that answers
    /// what .NET answers, an array and a class by reference or the class's own <c>Equals</c>, a type
    /// that does not decide by what the value turns out to be, and a tuple holding an array by the
    /// comparison generated from its element types. A record's member and a tuple's <c>Equals</c> are
    /// compared through it: <c>$eq.equals</c> walks an array element by element, so two records holding
    /// two arrays of the same items were equal where .NET compares the arrays by reference (#554).
    /// A type the model could not give keeps <c>$eq.equals</c>, what every member was compared by.
    /// <paramref name="hoist"/> names a generated comparison once, where a caller can hold it, so it is
    /// not rebuilt on every call.
    /// </summary>
    internal static string Compare(ITypeSymbol? type, string left, string right, Func<string, string>? hoist = null) =>
        $"{Comparer(type, hoist)}({left}, {right})";

    /// <summary>
    /// The function <see cref="Compare"/> calls for a value of <paramref name="type"/>, named on its own
    /// where a caller hands the comparison over rather than calling it (<c>$eq.equalsInstance</c>'s).
    /// <paramref name="equatable"/> false leaves <c>IEquatable&lt;T&gt;</c> out, for what a value's own
    /// <c>Equals(object)</c> answers, which never asks it: <c>object.Equals(a, b)</c> and the call through
    /// <c>object</c>.
    /// </summary>
    internal static string Comparer(ITypeSymbol? type, Func<string, string>? hoist = null, bool equatable = true)
    {
        if (type is null) return Eq.Equals;
        var (equality, valueSafe) = Describe(type, equatable);
        if (valueSafe) return Eq.Equals;
        return equality switch
        {
            // An array, and a class: its own Equals where a twin carries one, and identity otherwise,
            // never its members, which `sameKey` walks for a value that may be a tuple.
            null or "'item'" => Eq.SameItem,
            "'own'" => Eq.SameKey,
            "'gen'" => Eq.SameGeneric,
            _ => hoist?.Invoke(equality) ?? equality,
        };
    }

    /// <summary>
    /// The key of an interface's typed <c>Equals</c> contract a call or a twin names, or null for any other
    /// member: <c>IEquatable&lt;T&gt;.Equals</c> and an <c>Equals</c> an interface of the app's own declares
    /// (<see cref="TwinMethodName.TypedEquals"/>), as the interface's definition and the parameter's type,
    /// <c>System.IEquatable&lt;T&gt;|int</c>, and <c>*</c> for a type parameter, which the value's own class
    /// settles (generic code). The twin's <c>static $equatable</c> maps each key to the method answering it,
    /// which holds a name of its own there, so a call reaches the implementation of the contract it binds:
    /// <c>IEquatable&lt;int&gt; c; c.Equals(1)</c> asked nothing a <c>C : IEquatable&lt;int&gt;</c> had named, and
    /// answered by what <c>c</c> is (Copilot's third review of #947).
    /// </summary>
    internal static string? ContractKey(IMethodSymbol? contract)
    {
        if (contract is not { Name: "Equals", IsStatic: false, Parameters.Length: 1, ContainingType.TypeKind: TypeKind.Interface }
            || !(IsEquatableEquals(contract) || TwinMethodName.TypedEquals(contract.OriginalDefinition)))
            return null;
        return $"{contract.ContainingType.OriginalDefinition.ToDisplayString()}|{KeyOf(contract.Parameters[0].Type)}";
    }

    /// <summary>A contract's parameter as its key spells it: <c>*</c> for a type parameter, the type otherwise.</summary>
    private static string KeyOf(ITypeSymbol type) =>
        type is ITypeParameterSymbol ? "*" : type.OriginalDefinition.ToDisplayString();

    /// <summary>
    /// What a class's or a struct's twin names in <c>static $equatable</c>: each interface typed <c>Equals</c>
    /// contract it answers with a method of the app's own (<see cref="ContractKey"/>), to the name that method
    /// holds on the twin, its own <c>IEquatable&lt;T&gt;</c> under <c>|@</c> too, which generic code asks. Empty
    /// for a type that answers none.
    /// </summary>
    internal static IReadOnlyList<(string Contract, string Method)> Contracts(INamedTypeSymbol type) =>
        Answered(type).Select(entry => (entry.Contract, TwinMethodName.Of(entry.By))).ToList();

    /// <summary>Each of those contracts with the type it is over and the method that answers it. A method's name on the twin is not
    /// read here: it numbers the typed <c>Equals</c> of its class by where each is written.</summary>
    private static IEnumerable<(string Contract, ITypeSymbol Over, IMethodSymbol By)> Answered(INamedTypeSymbol type)
    {
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)) yield break;
        foreach (var face in type.AllInterfaces)
        {
            foreach (var contract in face.GetMembers("Equals").OfType<IMethodSymbol>())
            {
                if (ContractKey(contract) is not { } key
                    || type.FindImplementationForInterfaceMember(contract) is not IMethodSymbol implementation
                    || !TwinMethodName.TypedEquals(implementation))
                    continue;
                yield return (key, contract.Parameters[0].Type, implementation);
                if (IsEquatableEquals(contract) && SymbolEqualityComparer.Default.Equals(face.TypeArguments[0], type))
                    yield return ($"{face.OriginalDefinition.ToDisplayString()}{Self}", type, implementation);
            }
        }
    }

    /// <summary>What ends the key of a type's contract over itself, which generic code asks for.</summary>
    private const string Self = "|@";

    /// <summary>
    /// The object literal a twin's <c>static $equatableBy</c> holds, or null for a type no value has to be read for: the test
    /// that a value is of the type each contract is over, where the type answers one interface for several types, its own among
    /// them. Generic code asks such a contract with its type argument erased (<c>|*</c>), so the value settles which one it
    /// means. The test is written here, by the type the C# names: the runtime found it by the name of the value's class, which
    /// the served set does not keep, and a <c>decimal</c> was never found (#3065).
    /// <para>
    /// The narrower test goes first, a whole number's before a real's and a class's before its base's. One type nothing in the
    /// browser tells is the one left when no other matched, and two such are left out. Two forms of one generic type are such, since
    /// JavaScript erases what tells them apart. A class or a struct of this assembly is asked by the name its twin declares, with no
    /// import of its module (<see cref="TypesAskedByName"/>).
    /// </para>
    /// </summary>
    internal static string? ContractTests(INamedTypeSymbol type, ConversionContext context)
    {
        var tests = ToldApart(type)
            .SelectMany(face => TestsOf(face, type, context))
            .Select(entry => $"{JsStringLiteral.Quote(entry.Contract)}: ({TestedValue}{(context.TypeAnnotations ? ": any" : "")}) => {entry.Test}")
            .ToList();
        return tests.Count == 0 ? null : "{ " + string.Join(", ", tests) + " }";
    }

    /// <summary>The contracts of each interface a type answers for several types, its own among them: those a value is read to
    /// choose between.</summary>
    internal static IEnumerable<IGrouping<string, (string Contract, ITypeSymbol Over)>> ToldApart(INamedTypeSymbol type) =>
        Answered(type)
            .Where(entry => IsSelf(entry.Contract) || !SymbolEqualityComparer.Default.Equals(entry.Over, type))
            .Select(entry => (entry.Contract, entry.Over))
            .Concat(SynthesizedSelf(type))
            .GroupBy(entry => entry.Contract, StringComparer.Ordinal)
            .SelectMany(contract => contract.DistinctBy(entry => entry.Over, SymbolEqualityComparer.Default))
            .GroupBy(entry => entry.Contract[..entry.Contract.IndexOf('|')], StringComparer.Ordinal)
            .Where(face => face.Count() > 1);

    private const string TestedValue = "$value";

    private static bool IsSelf(string contract) => contract.EndsWith(Self, StringComparison.Ordinal);

    /// <summary>The contract over itself that C# writes for a record. No method of the twin's answers it, and a test does, so a
    /// record handed to one that is <c>IEquatable&lt;string&gt;</c> too is compared by its members.</summary>
    private static IEnumerable<(string Contract, ITypeSymbol Over)> SynthesizedSelf(INamedTypeSymbol type) =>
        type.IsRecord
            ? type.AllInterfaces
                .Where(face => face.TypeArguments is [var argument] && SymbolEqualityComparer.Default.Equals(argument, type)
                    && face.GetMembers().OfType<IMethodSymbol>().Any(IsEquatableEquals))
                .Select(face => ($"{face.OriginalDefinition.ToDisplayString()}{Self}", (ITypeSymbol)type))
            : [];

    private static IEnumerable<(string Contract, string Test)> TestsOf(
        IEnumerable<(string Contract, ITypeSymbol Over)> face, INamedTypeSymbol type, ConversionContext context)
    {
        var asked = face
            .Select(entry => (entry.Contract, entry.Over,
                Test: PatternConverter.TypeTest(entry.Over, TestedValue, context, byName: TypesAskedByName.Asks(type, entry.Over))))
            .GroupBy(entry => HeldAlike(entry.Over, entry.Test))
            .SelectMany(alike => alike.Key is null || alike.Count() == 1 ? alike : alike.Select(entry => (entry.Contract, entry.Over, Test: (string?)null)))
            .ToList();
        foreach (var (contract, _, test) in asked.Where(entry => entry.Test is not null).OrderBy(entry => Breadth(entry.Over)))
            yield return (contract, test!);
        var untold = asked.Where(entry => entry.Test is null).ToList();
        if (untold is [var left]) yield return (left.Contract, "true");
        // Two forms of one generic type share a key, so the map names one of their methods for both: no value is taken to it.
        foreach (var shared in untold.GroupBy(entry => entry.Contract, StringComparer.Ordinal).Where(shared => shared.Count() > 1))
            yield return (shared.Key, "false");
    }

    /// <summary>What two types share where their values are held alike and only their type arguments or elements differ, which the
    /// browser does not hold: an array and a list, or two forms of one generic type. Null for a type whose test is its own.</summary>
    private static string? HeldAlike(ITypeSymbol type, string? test) => type switch
    {
        IArrayTypeSymbol => "array",
        INamedTypeSymbol { IsGenericType: true } named when named.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>" => "array",
        INamedTypeSymbol { IsGenericType: true } named when named.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T => test,
        _ => null,
    };

    /// <summary>How much a test of <paramref name="type"/> takes, to ask the narrower one first: what tells a whole number or a
    /// char, then any number or text, then a class before each of its bases, then an interface.</summary>
    private static int Breadth(ITypeSymbol type)
    {
        const int anyClass = 1000;
        if (type.TypeKind == TypeKind.Interface) return anyClass + 1;
        if (type.SpecialType is SpecialType.System_String or SpecialType.System_Double or SpecialType.System_Single) return 1;
        if (type.IsValueType) return 0;
        var depth = 0;
        for (var at = type.BaseType; at is not null; at = at.BaseType) depth++;
        return anyClass - depth;
    }

    /// <summary>The object literal a twin's <c>static $equatable</c> holds (<see cref="Contracts"/>), or null for a
    /// type that answers no interface's typed <c>Equals</c>.</summary>
    internal static string? ContractMap(INamedTypeSymbol type)
    {
        var answered = Contracts(type);
        return answered.Count == 0
            ? null
            : "{ " + string.Join(", ", answered.Select(entry =>
                $"{JsStringLiteral.Quote(entry.Contract)}: {JsStringLiteral.Quote(entry.Method)}")) + " }";
    }

    /// <summary>The typed <c>Equals</c> of the app's own that answers the type's <c>IEquatable&lt;T&gt;</c> over
    /// itself, or null: what a record's synthesized <c>Equals(object)</c> asks.</summary>
    internal static IMethodSymbol? SelfMethod(INamedTypeSymbol type)
    {
        var face = type.AllInterfaces.FirstOrDefault(implemented =>
            implemented.OriginalDefinition.ToDisplayString() == "System.IEquatable<T>"
            && SymbolEqualityComparer.Default.Equals(implemented.TypeArguments[0], type));
        return face?.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault() is { } contract
            && type.FindImplementationForInterfaceMember(contract) is IMethodSymbol implementation
            && TwinMethodName.TypedEquals(implementation)
            ? implementation
            : null;
    }

    /// <summary>
    /// The contract of <c>IEquatable&lt;T&gt;</c> over the type itself, where a method of the app's own answers it:
    /// what <c>EqualityComparer&lt;T&gt;.Default</c> asks before <c>Equals(object)</c>, or null.
    /// </summary>
    internal static string? SelfContract(ITypeSymbol? type) =>
        type is INamedTypeSymbol named
        && Contracts(named).FirstOrDefault(entry => IsSelf(entry.Contract)) is { Method: not null } self
            ? self.Contract[..^1] + KeyOf(named)
            : null;

    /// <summary>
    /// The JavaScript of the function a tuple's or an anonymous type's own <c>Equals(object)</c> compares
    /// by, which its call and its method group both use, or null where <c>$eq.equals</c> answers it: a
    /// tuple's whose elements all compare by value. An anonymous type's is always the comparison generated
    /// from its members, which takes only an anonymous object of the same members, in the same order, for
    /// one of its type, as .NET checks the type before it reads a member: <c>$eq.equals</c> matches two
    /// plain objects by their keys in any order, and a record by its members (#743).
    /// </summary>
    internal static string? OwnEquals(INamedTypeSymbol type)
    {
        if (type.IsAnonymousType)
            return MemberEquality(type, MembersOf(type).Select(member => Describe(member.Type).Equality ?? "false").ToList());
        var (equality, valueSafe) = Describe(type);
        return valueSafe ? null : equality;
    }

    /// <summary>
    /// Whether <paramref name="method"/> is <c>System.IEquatable&lt;T&gt;.Equals(T)</c>, the member a call through
    /// the interface or through a type parameter it constrains binds: generic code's equality, which
    /// <c>EqualityComparer&lt;T&gt;.Default</c> asks too.
    /// </summary>
    internal static bool IsEquatableEquals(IMethodSymbol? method) =>
        method is { Name: "Equals", IsStatic: false, Parameters.Length: 1 }
        && method.ContainingType is { TypeKind: TypeKind.Interface, Arity: 1 } face
        && face.OriginalDefinition.ToDisplayString() == "System.IEquatable<T>";

    /// <summary>An anonymous type's members, in the order C# declares them and its object literal is written.</summary>
    private static IReadOnlyList<IPropertySymbol> MembersOf(INamedTypeSymbol anonymous) =>
        anonymous.GetMembers().OfType<IPropertySymbol>().ToList();

    /// <summary>An anonymous type's comparison, each member under the name it crosses as, by the equality
    /// <paramref name="parts"/> gives it, in the members' order.</summary>
    private static string MemberEquality(INamedTypeSymbol anonymous, IReadOnlyList<string> parts) =>
        $"{Eq.MemberEquality}({{ {string.Join(", ", MembersOf(anonymous).Zip(parts, (member, part) => $"{member.Name.ToCamelCase()}: {part}"))} }})";

    /// <summary>Whether a class, or a base of it below <c>object</c>, overrides <c>Equals(object)</c>,
    /// which <c>EqualityComparer&lt;T&gt;.Default</c> then asks.</summary>
    private static bool OverridesEquals(INamedTypeSymbol type)
    {
        for (var at = type; at is not null && at.SpecialType != SpecialType.System_Object; at = at.BaseType)
        {
            if (at.GetMembers("Equals").OfType<IMethodSymbol>()
                .Any(method => method.IsOverride && method.Parameters is [{ Type.SpecialType: SpecialType.System_Object }]))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Whether a value of this interface may be a value tuple, which is an array on the web and is
    /// compared by its elements: one of the interfaces <c>ValueTuple</c> implements, read from
    /// <c>ValueTuple</c> in the interface's own assembly. A collection's interface, or an app's, is
    /// none of them.
    /// </summary>
    private static bool MayHoldATuple(INamedTypeSymbol face) =>
        face.ContainingAssembly?.GetTypeByMetadataName("System.ValueTuple`2") is { } tuple
        && tuple.AllInterfaces.Any(implemented =>
            SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, face.OriginalDefinition));

    /// <summary>
    /// Refuses, where the call is written, a comparison that reaches an equality no twin holds, as a call bound to the
    /// member is refused (<see cref="HostOnlySymbolExtensions.ReportIfHostOnly"/>, EQ2010), and answers whether it did.
    /// A <c>[ServerOnly]</c> <c>Equals</c> is left out of its type's twin, so the comparison fell back to identity, or
    /// to the members a struct's twin compares, and answered what the server's method never would:
    /// <c>EqualityComparer&lt;C&gt;.Default.Equals(c, c)</c> answered true over an override that answers false, where
    /// <c>c.Equals(c)</c> was refused (Copilot's third review of #977). Each member the comparison may reach is asked in
    /// turn, and the first refusal is the one told. With <paramref name="ofAnyValue"/>, a value typed <c>object</c>, or by a type
    /// parameter constrained to nothing, is asked for each type it may be: a comparison the code names is, and one it does not name
    /// asks what the types say (#3278).
    /// </summary>
    internal static bool Refuses(ITypeSymbol? compared, bool equatable, SyntaxNode at, ConversionContext context, bool ofAnyValue = true) =>
        Reaches(compared, equatable, new Walk(context.SemanticModel?.Compilation ?? context.ProjectCompilation,
            (member, value) => (ofAnyValue || value.TypesItSays().Count > 0) && member.ReportIfHostOnly(at, context, value)));

    /// <summary>Whether what C# writes to compare two of <paramref name="type"/>, a record or a struct with no equality of its own,
    /// compares a part whose equality <paramref name="asks"/> takes (<see cref="ServerOnlyContracts"/>).</summary>
    internal static bool ComparesAPart(INamedTypeSymbol type, Compilation build, Func<IMethodSymbol, ITypeSymbol, bool> asks)
    {
        if (type is not ({ IsRecord: true } or { IsValueType: true })) return false;
        var walk = new Walk(build, asks);
        return !EqualitiesReached(type, equatable: false, build).Any(IsWritten) && ReachesAPart(type, walk);
    }

    /// <summary>What a comparison is asked, a member at a time, and the types it was asked of.</summary>
    private sealed record Walk(Compilation? Compilation, Func<IMethodSymbol, ITypeSymbol, bool> Asks)
    {
        internal HashSet<ITypeSymbol> Visited { get; } = new(SymbolEqualityComparer.Default);
    }

    private static bool IsWritten(IMethodSymbol member) => !member.IsImplicitlyDeclared && member.Locations.Any(location => location.IsInSource);

    private static bool Reaches(ITypeSymbol? compared, bool equatable, Walk walk)
    {
        var value = compared.UnwrapNullable() ?? compared;
        if (value is null || !walk.Visited.Add(value)) return false;
        // A value of several parts compares each with its own type's comparer.
        var parts = value switch
        {
            INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.Select(element => element.Type),
            INamedTypeSymbol { IsAnonymousType: true } anonymous => MembersOf(anonymous).Select(member => member.Type),
            INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments,
            _ => null,
        };
        if (parts is not null) return ReachesOne(parts, walk);
        var reached = EqualitiesReached(value, equatable, walk.Compilation).ToList();
        if (reached.Any(member => walk.Asks(member, value))) return true;
        // One the app wrote compares what its body says, which is asked where it is written.
        if (value is not (INamedTypeSymbol { IsValueType: true } or INamedTypeSymbol { IsRecord: true }) || reached.Any(IsWritten)) return false;
        return ReachesAPart((INamedTypeSymbol)value, walk);
    }

    private static bool ReachesOne(IEnumerable<ITypeSymbol> types, Walk walk) =>
        types.Select(type => Reaches(type, true, walk)).ToList().Contains(true);

    /// <summary>The parts a record's synthesized <c>Equals</c>, and a struct's that none overrides, compare: each member, and
    /// what a record takes from its base by the base's own <c>Equals</c>, called as <c>base.Equals</c> is, whatever a value of
    /// the base may be (#3278).</summary>
    private static bool ReachesAPart(INamedTypeSymbol type, Walk walk)
    {
        if (!type.Locations.Any(location => location.IsInSource)) return false;
        if (ReachesOne(type.GetMembers().OfType<IFieldSymbol>().Where(field => !field.IsStatic).Select(field => field.Type), walk)) return true;
        if (type.BaseType is not { IsRecord: true } over) return false;
        return SelfMethod(over) is { } written ? written.IsHostOnly() && walk.Asks(written, over) : ReachesAPart(over, walk);
    }

    /// <summary>
    /// The type whose values a call of .NET's finds by their default equality, or null for a call that finds none so: what a queue, a
    /// stack, a linked list and a collection are searched for, what a set takes and a dictionary's key, and what the two guards over
    /// equality compare. A sorted collection finds by order (<see cref="ValueOrdering.OrderedBy"/>), and a collection is built with what its
    /// own strategy asks.
    /// </summary>
    internal static ITypeSymbol? ComparedBy(ISymbol called)
    {
        if (called.ContainingType is not { } home || called is IMethodSymbol { MethodKind: MethodKind.Constructor }
            || called.Locations.Any(location => location.IsInSource)) return null;
        var kind = home.OriginalDefinition;
        switch ($"{kind.ContainingNamespace?.ToDisplayString()}.{kind.MetadataName}")
        {
            case "System.ArgumentOutOfRangeException" when called is IMethodSymbol { Name: "ThrowIfEqual" or "ThrowIfNotEqual", TypeArguments: [var guarded] }:
                return guarded;
            case "System.Collections.Generic.CollectionExtensions" when called is IMethodSymbol { Name: "GetValueOrDefault" or "TryAdd" or "Remove", TypeArguments: [var key, _] }:
                return key;
            case "System.Collections.Generic.HashSet`1" or "System.Collections.Generic.ISet`1" or "System.Collections.Generic.IReadOnlySet`1"
                or "System.Collections.Generic.Dictionary`2" or "System.Collections.Generic.IDictionary`2" or "System.Collections.Generic.IReadOnlyDictionary`2"
                when Takes(called, kind.TypeParameters[0]):
            case "System.Collections.Generic.Queue`1" or "System.Collections.Generic.Stack`1" or "System.Collections.Generic.LinkedList`1"
                or "System.Collections.Generic.ICollection`1" or "System.Collections.Generic.IList`1"
                when called.Name is "Contains" or "Find" or "FindLast" or "IndexOf" or "Remove" && Takes(called, kind.TypeParameters[0]):
                return home.TypeArguments[0];
            default:
                return null;
        }
    }

    /// <summary>Whether a member of a collection is given one of its elements, or its keys, or a sequence of them.</summary>
    internal static bool Takes(ISymbol called, ITypeParameterSymbol element) =>
        (called switch { IMethodSymbol method => method.OriginalDefinition.Parameters, IPropertySymbol property => property.OriginalDefinition.Parameters, _ => [] })
        .Any(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, element)
            || parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface, TypeArguments: [var one] } && SymbolEqualityComparer.Default.Equals(one, element));

    /// <summary>The runtime's <c>KeyEquality</c> for a comparison a call makes, as <see cref="Of(ITypeSymbol?)"/>
    /// writes it, with what it reaches refused.</summary>
    internal static string? Of(ITypeSymbol? type, SyntaxNode at, ConversionContext context)
    {
        Refuses(type, true, at, context);
        return Of(type);
    }

    /// <summary>
    /// The members a comparison of <paramref name="value"/>'s values reaches, each as a call bound to it would: the
    /// typed <c>Equals</c> of the app's answering the type's <c>IEquatable&lt;T&gt;</c>, where the default comparer asks
    /// it (<paramref name="equatable"/>) or a record's synthesized <c>Equals(object)</c> does, and otherwise the
    /// <c>Equals(object)</c> a call on the type binds: the override it declares or inherits, or <c>object</c>'s, through
    /// which the fence finds an override a value behind the type may carry. A type parameter's comparer asks the type
    /// argument's <c>IEquatable&lt;T&gt;</c> too, as .NET settles it at run time. An array reaches none: it is
    /// compared by reference, and nothing derives from it.
    /// </summary>
    private static IEnumerable<IMethodSymbol> EqualitiesReached(ITypeSymbol value, bool equatable, Compilation? compilation)
    {
        if (value is IArrayTypeSymbol) yield break;
        if (value is INamedTypeSymbol named && (equatable || named.IsRecord) && ElementEquality.SelfMethod(named) is { } typed)
        {
            yield return typed;
            yield break;
        }
        IMethodSymbol? objectEquals = null;
        for (var at = value as INamedTypeSymbol; at is not null && objectEquals is null; at = at.BaseType)
            objectEquals = at.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault(method =>
                IsObjectEquals(method) && (method.IsOverride || method.ContainingType.SpecialType == SpecialType.System_Object));
        objectEquals ??= compilation?.GetSpecialType(SpecialType.System_Object).GetMembers("Equals").OfType<IMethodSymbol>()
            .FirstOrDefault(IsObjectEquals);
        if (objectEquals is not null) yield return objectEquals;
        if (equatable && value is ITypeParameterSymbol
            && compilation?.GetTypeByMetadataName("System.IEquatable`1")?.Construct(value).GetMembers("Equals")
                .OfType<IMethodSymbol>().FirstOrDefault() is { } contract)
            yield return contract;

        static bool IsObjectEquals(IMethodSymbol method) =>
            method is { IsStatic: false, Parameters: [{ Type.SpecialType: SpecialType.System_Object }] };
    }

    /// <summary>The equality, and whether <c>$eq.equals</c> answers what it answers for a value of the
    /// type: what lets a tuple of such members be compared by <c>$eq.equals</c> whole. <paramref name="equatable"/>
    /// false leaves <c>IEquatable&lt;T&gt;</c> out (<see cref="Comparer"/>).</summary>
    private static (string? Equality, bool ValueSafe) Describe(ITypeSymbol? type, bool equatable = true)
    {
        var value = type.UnwrapNullable() ?? type;
        switch (value)
        {
            case null:
                return (null, false);
            // An array is found by reference, which `$eq.equals` would walk element by element.
            case IArrayTypeSymbol:
                return (null, false);
            case INamedTypeSymbol { IsTupleType: true } tuple:
                return Composite(tuple.TupleElements.Select(element => element.Type),
                    parts => $"{Eq.TupleEquality}({string.Join(", ", parts)})");
            case INamedTypeSymbol { IsAnonymousType: true } anonymous:
                return Composite(MembersOf(anonymous).Select(member => member.Type), parts => MemberEquality(anonymous, parts));
            case INamedTypeSymbol pair when BoundaryShape.IsPair(pair):
                return Composite(pair.TypeArguments, parts => $"{Eq.PairComparer}({string.Join(", ", parts)})");
        }

        // IEquatable<T> of the app's own, which EqualityComparer<T>.Default asks before Equals(object): a typed
        // Equals is no `equals` of the twin, so a set of the type found nothing by it (#947's second review).
        if (equatable && SelfContract(value) is { } self) return ($"{Eq.Equatable}({JsStringLiteral.Quote(self)})", false);
        if (LinqKeys.ComparesByValue(value)) return ("true", true);
        return value switch
        {
            { SpecialType: SpecialType.System_Object or SpecialType.System_ValueType or SpecialType.System_Enum } => ("'own'", false),
            // An interface no tuple implements holds a value found by reference or its own Equals: a
            // list behind IReadOnlyList<int> compared by its elements found another list equal (#554).
            INamedTypeSymbol { TypeKind: TypeKind.Interface } face when !MayHoldATuple(face) => ("'item'", false),
            // A type parameter's default comparer is the value's own IEquatable<T> where it has one, which
            // .NET settles at run time: by 'own', a generic List<T>.Contains never asked it (#947's third review).
            ITypeParameterSymbol when equatable => ("'gen'", false),
            { TypeKind: TypeKind.Interface or TypeKind.TypeParameter or TypeKind.Dynamic } => ("'own'", false),
            // A class of the app's or a library's, never a special one: `string` overrides Equals too,
            // and is a primitive on this side, which SameValueZero compares by value already. One that
            // overrides Equals is asked it, its twin's or a reference tuple's members; one that does not
            // is found by reference: a List<int> is an array here, which the members' comparison found
            // equal to another list of the same items, in a set or a Contains alike.
            INamedTypeSymbol { TypeKind: TypeKind.Class, SpecialType: SpecialType.None } named =>
                (OverridesEquals(named) ? "'own'" : "'item'", false),
            // Everything else by identity, a delegate included, which `$eq.equals` compares the same way.
            _ => (null, true),
        };
    }

    /// <summary>A tuple's, an anonymous type's or a pair's equality from its members': <c>$eq.equals</c>
    /// whole when every member compares as it compares them, and the generated comparison otherwise.</summary>
    private static (string? Equality, bool ValueSafe) Composite(IEnumerable<ITypeSymbol> members,
        Func<IReadOnlyList<string>, string> generated)
    {
        var parts = members.Select(member => Describe(member)).ToList();
        if (parts.All(part => part.ValueSafe)) return ("true", true);
        return (generated(parts.Select(part => part.Equality ?? "false").ToList()), false);
    }
}
