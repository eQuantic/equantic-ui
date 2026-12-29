using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The contracts a <c>[ServerOnly]</c> method fulfils for a type that crosses: the interface members it
/// implements, for the type that declares it and for every type that takes it from a base, and the
/// methods it overrides, up to the root of the chain. No twin holds such a method
/// (<see cref="Parser.ComponentParser.StaysOnTheServer"/>), so a call bound to one of its contracts may
/// reach, in the browser, a member the twin does not have: <c>((IShape)circle).Area()</c> threw a
/// TypeError, and <c>((Named)derived).Name()</c> ran the base's method where .NET ran the server's. A
/// call bound to the method itself carries the attribute and is refused by it. A call through the
/// contract binds to a member that carries none, and is refused by this (EQ2010, asked by
/// <see cref="HostOnlySymbolExtensions.ReportIfHostOnly"/>).
/// <para>
/// A call reaches the method only where its receiver can be a type that takes it, so the question is
/// asked of the call's receiver too. A call bound to another override that is not <c>[ServerOnly]</c>
/// dispatches at or below that override, and a call made on a sibling of the method's type, through
/// it or bare inside it, never reaches the method at all: compared by the root of the chain alone,
/// <c>new Plain().Name()</c> and <c>new Mute().Name()</c> were refused beside a <c>Derived</c> that
/// keeps its own <c>Name</c> on the server. A receiver whose type is not known (a type parameter
/// constrained to nothing) may be any of them.
/// </para>
/// <para>
/// The <c>Equals</c> C# writes for a record asks the one the record keeps, or a part's, so it fulfils <c>object</c>'s contract
/// where a value says that it may be that record (#3278): through its base record, an interface it takes, a type parameter
/// constrained to one. A value typed <c>object</c> says of none that it may be there, and refusing it would refuse each
/// comparison of two of them for one record nobody put there.
/// </para>
/// <para>
/// A default of an interface that is declared inside a type kept out is fulfilled on the server too, for every type that
/// crosses and takes it (#3190): no twin holds it (<see cref="DefaultInterfaceMembers.Of"/>), and the call binds to the
/// contract, the interface's own or the one it implements. It may be a property or an indexer, which carries no mark of its
/// own (EQ2019) and stays with its interface all the same.
/// </para>
/// <para>
/// A contract the browser calls for itself is no question about the call (<see cref="LeftOnTheServer"/>). .NET's walks a
/// sequence, compares, disposes and writes a text with no name in the code that says so, and the calls it does write are
/// lowered each in a way of its own, so a type that leaves one on the server is refused, once, and nothing that may hold it
/// is asked: a question about every walk refused each array of the app's for one enumerator nobody used.
/// </para>
/// <para>
/// It is a question about the BUILD. A project the app references calls its own contract, which only
/// the app fulfils, and a file of that project is converted in its project's compilation, which sees
/// nothing of the app. So the contracts are read once over the app's compilation and every compilation
/// it references (<see cref="ConversionContext.ProjectCompilation"/>), and a member or a type is found
/// by what it IS, its assembly and its documentation id, never by its symbol: a file the build does not
/// hold as it is, an editor's buffer, is converted in a compilation made for it, whose symbols compare
/// equal to none of the build's, as <see cref="Services.ResourceCatalogIds"/> found first.
/// </para>
/// </summary>
internal static class ServerOnlyContracts
{
    /// <summary>A member a call through a contract may reach, which no twin holds.</summary>
    /// <param name="Name">The member, by its type and its name.</param>
    /// <param name="WithItsType">Whether the type that declares it is what stays on the server, and not the member alone.</param>
    /// <param name="MarkedOn">What is marked, quoted, where it is not the member itself (<see cref="MarksOf"/>).</param>
    internal readonly record struct Reached(string Name, bool WithItsType, string? MarkedOn = null);

    /// <summary>One way a contract is fulfilled on the server only: the member, and every type a receiver may be declared as
    /// and still hold a type that takes it, keyed by the open type's key. The equality C# writes is reached only by a receiver whose
    /// type says it may hold such a type (<paramref name="WhereSaid"/>).</summary>
    private sealed record Fulfilment(Reached Member, IReadOnlyDictionary<string, IReadOnlyList<INamedTypeSymbol>> Receivers, bool WhereSaid);

    /// <summary>Each build's contracts, by the member's key.</summary>
    private static readonly ConditionalWeakTable<Compilation, IReadOnlyDictionary<string, IReadOnlyList<Fulfilment>>> Read = new();

    /// <summary>
    /// The members that stay on the server which a call bound to <paramref name="contract"/>, made on
    /// <paramref name="receiver"/>, may reach on a type that crosses, by name, in order: none for a member that is no
    /// contract, and for one no such member fulfils.
    /// </summary>
    /// <param name="contract">The method a call, or a method group, binds, or the property or indexer a read or a write
    /// does.</param>
    /// <param name="receiver">The type the call is made on, asked only of a contract such a member
    /// fulfils; null where it is not known, which may be any.</param>
    /// <param name="build">The compilation the build reads every project from.</param>
    internal static IReadOnlyList<Reached> FulfilledOnTheServer(ISymbol contract, Func<ITypeSymbol?> receiver,
        Compilation build)
    {
        // Only an interface member and a method that can be overridden dispatch to another body. A sealed one of an interface
        // that stays is the one a call runs, whatever takes the interface. One that answers another interface's is called through
        // that one alone, and is what the type that has it from there is asked for (LeftOnTheServer).
        if (contract is { IsVirtual: false, IsAbstract: false, IsOverride: false })
            return !contract.IsStatic && contract is not (IMethodSymbol { ExplicitInterfaceImplementations.Length: > 0 } or IPropertySymbol { ExplicitInterfaceImplementations.Length: > 0 })
                && IsKeptWithItsType(contract.ContainingType) ? [new Reached(NameOf(contract), WithItsType: true)] : [];
        return Key(contract) is { } key && Read.GetValue(build, Of).TryGetValue(key, out var fulfilments)
            ? Reachable(receiver(), fulfilments).ToList()
            : [];
    }

    /// <summary>The members of <paramref name="fulfilments"/> a value declared as <paramref name="receiver"/> may answer with.</summary>
    private static IEnumerable<Reached> Reachable(ITypeSymbol? receiver, IReadOnlyList<Fulfilment> fulfilments)
    {
        var said = receiver.TypesItSays().Select(type => (Type: type, Open: Key(type))).Where(type => type.Open is not null).ToList();
        return fulfilments.Where(fulfilment => (said.Count > 0 || !fulfilment.WhereSaid) && said.All(type => CanHold(fulfilment.Receivers, type.Open!, type.Type)))
            .Select(fulfilment => fulfilment.Member).Distinct().OrderBy(member => member.Name, StringComparer.Ordinal);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<Fulfilment>> Of(Compilation build)
    {
        var compilations = build.ReferencedCompilations().Prepend(build).ToList();
        var serverOnly = compilations.SelectMany(ServerOnlyMethods).ToList();
        var fulfilled = new Dictionary<string, List<Fulfilment>>(StringComparer.Ordinal);
        var receivers = new Dictionary<INamedTypeSymbol, IReadOnlyDictionary<string, IReadOnlyList<INamedTypeSymbol>>>(
            SymbolEqualityComparer.Default);

        void Add(ISymbol contract, INamedTypeSymbol type, ISymbol member, bool withItsType = false) =>
            Fulfils(contract, type, new Reached(NameOf(member), withItsType, withItsType ? null : MarksOf(member)));

        void Fulfils(ISymbol contract, INamedTypeSymbol type, Reached member, bool whereSaid = false)
        {
            if (Key(contract) is not { } key) return;
            if (!receivers.TryGetValue(type, out var through)) receivers[type] = through = Receivers(type);
            if (!fulfilled.TryGetValue(key, out var fulfilments)) fulfilled[key] = fulfilments = [];
            fulfilments.Add(new Fulfilment(member, through, whereSaid));
        }

        // What each overrides, up to the root, for the type that declares it: a receiver of a type below
        // it binds a call to the method itself, or to an override below it. A type kept out takes no
        // part, and none derived from it crosses.
        foreach (var method in serverOnly.Where(method => !method.ContainingType.IsKeptOut()))
        {
            for (var overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OriginalDefinition.OverriddenMethod)
                Add(overridden, method.ContainingType, method);
            if (method.ContainingType is { IsRecord: true } record && SymbolEqualityComparer.Default.Equals(Strategies.ElementEquality.SelfMethod(record), method))
                foreach (var asked in EqualitiesOf(record, build)) Fulfils(asked, record, new Reached(NameOf(method), WithItsType: false, MarksOf(method)), whereSaid: true);
        }

        // What it implements, for each type that crosses and takes it: the type that declares it, and a
        // type derived from that one that implements an interface through it. And what an interface kept out
        // implements by default, for each type that crosses and takes that.
        var methods = serverOnly.ToHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        var declaring = serverOnly.Select(method => method.ContainingType.OriginalDefinition)
            .ToHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var type in compilations.SelectMany(compilation => compilation.Assembly.GlobalNamespace.TypesWithin()))
        {
            // An interface is no value a receiver holds: it hands what it implements to the types that take it.
            if (type.TypeKind == TypeKind.Interface || !Takes(type, declaring) && !type.AllInterfaces.Any(IsKeptWithItsType)
                || type.IsKeptOut())
                continue;
            foreach (var member in type.AllInterfaces.SelectMany(@interface => @interface.GetMembers()))
            {
                if (member is not (IPropertySymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator
                        or MethodKind.Conversion or MethodKind.EventAdd or MethodKind.EventRemove or MethodKind.PropertyGet })
                    || (IterableTwin.GenericAnswer(type, member) ?? type.FindImplementationForInterfaceMember(member))?.OriginalDefinition is not { } implementation)
                    continue;
                if (implementation is IMethodSymbol method && ServerContract.RunOn(type, method) is { } run && methods.Contains(run)) Add(member, type, run);
                // A static one is reached through a type parameter alone, which is refused for every interface's (EQ2018).
                else if (!member.IsStatic && IsKeptWithItsType(implementation.ContainingType) && !IsCalledByTheBrowser(member.ContainingType))
                    Add(member, type, implementation, withItsType: true);
            }
        }

        // What C# writes to compare two records, or two structs, asks each part, so a type that writes no equality of its own answers
        // with its part's: a value of its base, or of an interface it takes, reaches the member the part keeps. Read until nothing is
        // added, since a part may be typed as the base of another such type.
        if (serverOnly.Any(method => method.Name.EndsWith(nameof(Equals), StringComparison.Ordinal)))
        {
            var comparing = compilations.SelectMany(compilation => compilation.Assembly.GlobalNamespace.TypesWithin())
                .Where(type => type is { IsRecord: true } or { TypeKind: TypeKind.Struct } && !type.IsKeptOut()).ToList();
            for (var before = -1; before != comparing.Count;)
            {
                before = comparing.Count;
                comparing.RemoveAll(type =>
                {
                    Reached? kept = null;
                    bool Asks(IMethodSymbol member, ITypeSymbol value)
                    {
                        var reached = ReachedBy(member, value);
                        kept ??= reached;
                        return reached is not null;
                    }
                    if (!Strategies.ElementEquality.ComparesAPart(type, build, Asks)) return false;
                    foreach (var contract in EqualitiesOf(type, build)) Fulfils(contract, type, kept!.Value, whereSaid: true);
                    return true;
                });
            }
        }

        Reached? ReachedBy(IMethodSymbol member, ITypeSymbol value) =>
            ServerContract.Keeps(member) ? new Reached(NameOf(member), WithItsType: false, MarksOf(member))
            : value.TypesItSays().Count > 0 && Key(member) is { } key && fulfilled.TryGetValue(key, out var fulfilments) ? Reachable(value, fulfilments).Cast<Reached?>().FirstOrDefault()
            : null;

        return fulfilled.ToDictionary(entry => entry.Key, entry => (IReadOnlyList<Fulfilment>)entry.Value,
            StringComparer.Ordinal);
    }

    /// <summary>What a call may bind to and run the equality C# writes for <paramref name="type"/>, which asks its own typed
    /// <c>Equals</c> and its parts' (#3278): <c>object</c>'s, its base record's, each up to the root, and its own
    /// <c>IEquatable&lt;T&gt;</c>'s where C# writes that one too.</summary>
    private static IEnumerable<ISymbol> EqualitiesOf(INamedTypeSymbol type, Compilation build)
    {
        if (!type.IsRecord)
            foreach (var asked in build.GetSpecialType(SpecialType.System_Object).GetMembers(nameof(Equals)).Where(member => !member.IsStatic)) yield return asked;
        foreach (var written in type.GetMembers(nameof(Equals)).OfType<IMethodSymbol>().Where(written => written is { IsImplicitlyDeclared: true, IsOverride: true }))
            for (var overridden = written.OverriddenMethod; overridden is not null; overridden = overridden.OriginalDefinition.OverriddenMethod)
                yield return overridden;
        foreach (var asked in type.AllInterfaces.SelectMany(face => face.GetMembers(nameof(Equals))).OfType<IMethodSymbol>()
                     .Where(asked => Strategies.ElementEquality.IsEquatableEquals(asked) && type.FindImplementationForInterfaceMember(asked) is { IsImplicitlyDeclared: true }))
            yield return asked;
    }

    /// <summary>
    /// The methods, operators, conversions and event accessors of a compilation's source that no twin holds,
    /// found by the rule the emitters leave them out by: a project's every member is not bound to learn which
    /// few they are, since the rule binds only a member that writes an attribute, is partial or can be handed a
    /// mark (<see cref="Parser.ComponentParser.MayBeHandedAMark"/>). An
    /// event's <c>[ServerOnly]</c> accessor fulfils the interface's accessor and overrides the base's as a
    /// method does (#1512), and a field-like event has two, which C# writes (#3277).
    /// </summary>
    private static IEnumerable<IMethodSymbol> ServerOnlyMethods(Compilation compilation)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var declaration in tree.GetRoot()
                         .DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax
                             or EventDeclarationSyntax or AccessorListSyntax)
                         .Where(node => node is BaseMethodDeclarationSyntax or EventFieldDeclarationSyntax or AccessorDeclarationSyntax { Parent.Parent: EventDeclarationSyntax }))
            {
                if (declaration is EventFieldDeclarationSyntax field)
                {
                    if (field.AttributeLists.Count == 0 && !Parser.ComponentParser.MayBeHandedAMark(field)) continue;
                    foreach (var variable in field.Declaration.Variables)
                        if (model.GetDeclaredSymbol(variable) is IEventSymbol { AddMethod: { } add, RemoveMethod: { } remove })
                            foreach (var accessor in new[] { add, remove }.Where(ServerContract.Keeps))
                                yield return accessor;
                    continue;
                }
                if (!Parser.ComponentParser.StaysOnTheServer(declaration, inAComponent: false, model)) continue;
                if (model.GetDeclaredSymbol(declaration) is IMethodSymbol method) yield return method;
            }
        }
    }

    /// <summary>Whether <paramref name="type"/> is an interface the type around it keeps on the server, the only way one is:
    /// C# lets no interface carry the mark.</summary>
    private static bool IsKeptWithItsType(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Interface, ContainingType: not null } && type.IsKeptOut();

    /// <summary>
    /// A contract the browser calls for itself which <paramref name="type"/> has only from an interface that stays on the
    /// server (#3190), with the default that fulfils it, or null where it leaves none there. The non-generic walk of a type
    /// that has the generic one is not asked: the browser never calls it, whoever writes the usual line for it
    /// (<see cref="IterableTwin.AnswersWithTheGenericOne"/>).
    /// </summary>
    internal static (ISymbol Contract, ISymbol Kept)? LeftOnTheServer(INamedTypeSymbol type)
    {
        if (!type.AllInterfaces.Any(IsKeptWithItsType)) return null;
        foreach (var contract in type.AllInterfaces.Where(IsCalledByTheBrowser).SelectMany(face => face.GetMembers()))
            if (contract is IPropertySymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary }
                && type.FindImplementationForInterfaceMember(contract) is { } kept && IsKeptWithItsType(kept.ContainingType)
                && !Services.PlainClassModule.IsServerOnly(kept) && !IterableTwin.AnswersWithTheGenericOne(type, contract))
                return (contract, kept);
        return null;
    }

    /// <summary>Whether the browser calls <paramref name="contract"/>'s members with nothing in the code that says so: one of
    /// .NET's own, which the lowering of a walk, an equality, an order, a text and a disposal ask, and one of the SDK's, which
    /// its runtime does. Any other of .NET's (<c>IProgress&lt;T&gt;</c>, <c>ICloneable</c>) is called where the code says so, and is
    /// asked there. The status a page answers with is the server's to read, and a property cannot say so (EQ2019).</summary>
    private static bool IsCalledByTheBrowser(INamedTypeSymbol contract) =>
        contract.IsRuntimeProvided() ? contract.Name != "IHandleStatus" : !contract.Locations.Any(location => location.IsInSource)
            && contract.ContainingNamespace?.ToDisplayString() switch
            {
                "System" => contract.Name is nameof(IDisposable) or nameof(IAsyncDisposable) or nameof(IEquatable<int>) or nameof(IComparable) or nameof(IFormattable),
                "System.Collections" => contract.Name is not (nameof(System.Collections.IStructuralEquatable) or nameof(System.Collections.IStructuralComparable)),
                "System.Collections.Generic" => true,
                _ => false,
            };

    /// <summary>Whether <paramref name="type"/> is, derives from or implements a type that declares a
    /// <c>[ServerOnly]</c> method: no other type can implement an interface through one.</summary>
    private static bool Takes(INamedTypeSymbol type, HashSet<INamedTypeSymbol> declaring)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (declaring.Contains(at.OriginalDefinition)) return true;
        return type.AllInterfaces.Any(@interface => declaring.Contains(@interface.OriginalDefinition));
    }

    /// <summary>Every type a receiver may be declared as and hold a <paramref name="type"/>, grouped by
    /// the open type's key.</summary>
    private static IReadOnlyDictionary<string, IReadOnlyList<INamedTypeSymbol>> Receivers(INamedTypeSymbol type)
    {
        var byOpen = new Dictionary<string, List<INamedTypeSymbol>>(StringComparer.Ordinal);
        void Record(INamedTypeSymbol candidate)
        {
            if (Key(candidate) is not { } open) return;
            if (!byOpen.TryGetValue(open, out var list)) byOpen[open] = list = [];
            list.Add(candidate);
        }
        for (var at = type; at is not null; at = at.BaseType) Record(at);
        foreach (var @interface in type.AllInterfaces) Record(@interface);
        return byOpen.ToDictionary(entry => entry.Key, entry => (IReadOnlyList<INamedTypeSymbol>)entry.Value,
            StringComparer.Ordinal);
    }

    private static bool CanHold(IReadOnlyDictionary<string, IReadOnlyList<INamedTypeSymbol>> receivers,
        string open, INamedTypeSymbol receiver) =>
        receivers.TryGetValue(open, out var candidates)
        && candidates.Any(candidate => GenericArgumentsMatch(candidate, receiver));

    private static bool GenericArgumentsMatch(INamedTypeSymbol implemented, INamedTypeSymbol receiver)
    {
        if (!receiver.IsGenericType) return true;
        var parameters = receiver.OriginalDefinition.TypeParameters;
        if (implemented.TypeArguments.Length != parameters.Length || receiver.TypeArguments.Length != parameters.Length)
            return true;
        for (var i = 0; i < parameters.Length; i++)
            if (!TypeArgumentMatches(implemented.TypeArguments[i], receiver.TypeArguments[i], parameters[i].Variance))
                return false;
        return true;
    }

    private static bool TypeArgumentMatches(ITypeSymbol implementedArg, ITypeSymbol receiverArg, VarianceKind variance)
    {
        if (implementedArg is ITypeParameterSymbol || receiverArg is ITypeParameterSymbol) return true;
        if (SameClosedType(implementedArg, receiverArg)) return true;
        return variance switch
        {
            VarianceKind.Out => IsReferenceAssignable(implementedArg, receiverArg),
            VarianceKind.In => IsReferenceAssignable(receiverArg, implementedArg),
            _ => false,
        };
    }

    private static bool IsReferenceAssignable(ITypeSymbol subtype, ITypeSymbol supertype)
    {
        if (!subtype.IsReferenceType || !supertype.IsReferenceType) return false;
        if (supertype.SpecialType == SpecialType.System_Object) return true;
        if (subtype is IArrayTypeSymbol subArray)
        {
            if (supertype is IArrayTypeSymbol superArray && subArray.Rank == superArray.Rank)
                return SameClosedType(subArray.ElementType, superArray.ElementType)
                       || IsReferenceAssignable(subArray.ElementType, superArray.ElementType);
            if (supertype.SpecialType == SpecialType.System_Array) return true;
            return supertype is INamedTypeSymbol superInterface && Key(superInterface) is { } ifaceKey
                   && subArray.AllInterfaces.Any(candidate =>
                       Key(candidate) == ifaceKey && GenericArgumentsMatch(candidate, superInterface));
        }
        if (subtype is not INamedTypeSymbol subNamed
            || supertype is not INamedTypeSymbol superNamed
            || Key(superNamed) is not { } targetKey)
            return false;
        for (var at = subNamed; at is not null; at = at.BaseType)
            if (Key(at) == targetKey && GenericArgumentsMatch(at, superNamed)) return true;
        return subNamed.AllInterfaces.Any(@interface =>
            Key(@interface) == targetKey && GenericArgumentsMatch(@interface, superNamed));
    }

    private static bool SameClosedType(ITypeSymbol left, ITypeSymbol right) =>
        ClosedKey(left) is { } key && key == ClosedKey(right);

    private static string? ClosedKey(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => ClosedKey(array.ElementType) is { } element ? $"{element}[]" : null,
        INamedTypeSymbol { IsGenericType: true } named when Key(named) is { } open =>
            $"{open}<{string.Join(",", named.TypeArguments.Select(argument => ClosedKey(argument) ?? "?"))}>",
        INamedTypeSymbol named => Key(named),
        _ => null,
    };

    /// <summary>What a member or a type IS in every compilation of one build: its definition's assembly
    /// and documentation id. Null for one that has no id.</summary>
    private static string? Key(ISymbol symbol)
    {
        var definition = symbol.OriginalDefinition;
        return definition.GetDocumentationCommentId() is { } id ? $"{definition.ContainingAssembly?.Name}:{id}" : null;
    }

    /// <summary>What keeps <paramref name="member"/> on the server, quoted, as a message says where to take the marks off: itself, and
    /// each member that hands it one, by its event for an accessor's. Null where the only mark is its own, which a message
    /// that names it says already.</summary>
    internal static string? MarksOf(ISymbol member)
    {
        var handed = MarksHandedTo(member);
        if (!ServerContract.IsMarked(member)) return handed;
        var itself = $"'{NameOf((member as IMethodSymbol)?.AssociatedSymbol ?? member)}'";
        return handed is not null ? $"{itself} and {handed}" : member is IMethodSymbol { AssociatedSymbol: IEventSymbol } ? itself : null;
    }

    /// <summary>The members that hand <paramref name="member"/> a mark, quoted, or null where none does.</summary>
    internal static string? MarksHandedTo(ISymbol member) => ServerContract.MarksHandedTo(member) is { Count: > 0 } marks
        ? string.Join(" and ", marks.Select(marked => $"'{NameOf(marked.AssociatedSymbol ?? marked)}'").Distinct())
        : null;

    /// <summary>A member as a message names it: its type, and the name it has on its contract.</summary>
    internal static string NameOf(ISymbol member)
    {
        ISymbol? contract = member switch
        {
            IMethodSymbol method => method.ExplicitInterfaceImplementations.FirstOrDefault(),
            IPropertySymbol property => property.ExplicitInterfaceImplementations.FirstOrDefault(),
            _ => null,
        };
        return $"{member.ContainingType.ToDisplayString()}.{(contract ?? member).Name}";
    }
}
