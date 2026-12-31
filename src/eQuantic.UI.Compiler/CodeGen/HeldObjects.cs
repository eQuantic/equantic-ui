using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What becomes of the objects a component that prefetches holds: which cross as data, which are made again on their
/// class, and which the build refuses, because the server put in one what no wire carries (#2922).
/// <para>
/// The component's code runs on both sides, so the browser has an object of its own where a field starts with one, and it
/// is given what the server's shows. What a class keeps to itself (<see cref="OwnState"/>) is the browser's own object's,
/// which is the server's unless the prefetch worked on it. Where it did (<see cref="HeldChanges"/>), and the code the
/// browser runs reads what the class keeps (<see cref="BrowserCode"/>), the build refuses it (EQ2021). Where nothing reads
/// it the object crosses as what it shows: an aggregate that keeps a version for its repository is data to a page that
/// draws its lines.
/// </para>
/// <para>
/// A member of an interface's type never crosses: the browser resolves a service for itself, and nothing sent says which
/// class answers any other. One the prefetch gives a value is refused where the browser reads the member.
/// </para>
/// <para>
/// A component handed on whole to code the build has no source of (<c>loader.Fill(this)</c>, a prefetch a package's base
/// declares) may have had anything done to what it holds. What it shows crosses, and the build warns of what the browser
/// reads besides.
/// </para>
/// </summary>
internal sealed class HeldObjects
{
    private readonly Compilation _compilation;
    private readonly OwnState _ownState;
    private readonly HeldChanges _changes;
    private readonly MadeInPlace _made;
    private readonly ComponentChain _chain;
    private readonly Action<SyntaxNode, ConversionSeverity, string> _report;
    private readonly Lazy<BrowserCode> _browser;
    /// <summary>The types of what the component holds as an <c>object</c>, where one crosses.</summary>
    private readonly Lazy<IReadOnlyCollection<ITypeSymbol>> _put;
    private readonly Lazy<ServerWrites> _server;
    /// <summary>What the component's constructors do, and what the code both sides run does.</summary>
    private readonly Lazy<MemberWrites> _starts;
    private readonly Lazy<MemberWrites> _onBothSides;
    /// <summary>What the component's code does where code of another assembly, handed the component, may call it.</summary>
    private readonly Lazy<MemberWrites> _inReach;
    private readonly OutsideReads _outside;
    private readonly Dictionary<ISymbol, IReadOnlyList<HeldWork>> _workOn = new(SymbolEqualityComparer.Default);
    private readonly Dictionary<INamedTypeSymbol, Construction> _constructions = new(SymbolEqualityComparer.Default);

    /// <param name="component">The component the server carries values to.</param>
    /// <param name="compilation">The compilation it is declared in.</param>
    /// <param name="report">Reports EQ2021 at a node, with its message.</param>
    public HeldObjects(INamedTypeSymbol component, Compilation compilation, Action<SyntaxNode, ConversionSeverity, string> report)
    {
        _compilation = compilation;
        _ownState = new OwnState(compilation);
        _outside = new OutsideReads(compilation);
        _changes = new HeldChanges(compilation, _outside);
        _made = new MadeInPlace(compilation);
        _report = report;
        _chain = component.Chain(compilation);
        _put = new(() => HeldTypes.CrossesTo(_chain) ? HeldTypes.PutIn(_chain, compilation) : []);
        _browser = new(() => new BrowserCode(_chain, compilation, _outside, _put.Value));
        _server = new(() => new ServerWrites(_chain));
        // A primary constructor's declaration is the whole type, and it has no body of its own.
        _starts = new(() => WorkOf(_chain.Types.SelectMany(type => type.InstanceConstructors)
            .Where(made => made.ReadDeclarations().Any(reference => reference.GetSyntax() is ConstructorDeclarationSyntax))));
        _onBothSides = new(() => WorkOf(_chain.Types.SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>()
            .Where(method => method.MethodKind is not (MethodKind.Constructor or MethodKind.StaticConstructor) && !BrowserCode.IsTheServers(method))));
        _inReach = new(() => WorkOf(_chain.Types.SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>()
            .Where(method => method is { DeclaredAccessibility: Accessibility.Public, IsOverride: false, MethodKind: MethodKind.Ordinary or MethodKind.PropertySet }
                && !ServerWrites.IsPrefetch(method))));
    }

    private MemberWrites WorkOf(IEnumerable<IMethodSymbol> methods)
    {
        var writes = new MemberWrites(_chain);
        foreach (var method in methods) writes.Read(method);
        return writes;
    }

    /// <summary>Whether the browser runs the code of a class, or asks which of those that derive from it a value is, so
    /// one of it is made on its twin.</summary>
    public bool Runs(INamedTypeSymbol type) => _browser.Value.Runs(type) || AsksWhich(type) is not null;

    /// <summary>The types this component's module says how to build where it holds a value as an <c>object</c> (#3165).</summary>
    public HeldTypes Types() => new(_put.Value.Concat(_browser.Value.TakenFor), _compilation);

    /// <summary>
    /// Refuses what the prefetch puts in a member that says nothing of it (<c>object? _held</c>) where the browser could not have it: a
    /// value nothing there stands for, and an object that keeps to itself what the browser reads, as one held by its own type is refused.
    /// </summary>
    public void RefuseWhatIsPut(Action<SyntaxNode, string> report)
    {
        if (_put.Value.Count == 0) return;
        foreach (var work in _server.Value.Work.Where(work => work.Replaces && HeldTypes.IsHeld(work.Member.TypeHeld())))
        {
            if (work.At is not AssignmentExpressionSyntax { Right: { } value } || _compilation.ModelOf(value.SyntaxTree)?.GetTypeInfo(value).Type is not { } given) continue;
            if (HeldTypes.Refuses(given, _compilation)) report(value, given.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            else Crosses(work.Member, given);
        }
    }

    private ISymbol? AsksWhich(INamedTypeSymbol type) => _browser.Value.AsksWhich(type, Below(type));

    /// <summary>The classes a value held as <paramref name="type"/> may be of instead.</summary>
    public IEnumerable<INamedTypeSymbol> Below(INamedTypeSymbol type) => DerivedClasses.Of(type, _compilation);

    /// <summary>
    /// Refuses a prefetch that gives a member of an interface's type a value the browser reads, or that works on the object
    /// the member starts with: the hydration manifest leaves it out, since the browser resolves a service for itself. What
    /// it does to a hand of the host, which the manifest leaves out too, is EQ2117, where the generator reads it.
    /// </summary>
    public void RefuseWhatIsLeftOut()
    {
        if (!_chain.Types[0].AllInterfaces.Any(face => face.Name == "IServerPrefetch")) return;
        foreach (var member in _chain.Types.SelectMany(type => type.GetMembers().Concat(type.InstanceConstructors.SelectMany(made => made.Parameters))))
        {
            if (member is { IsStatic: false, IsImplicitlyDeclared: false } && member.TypeHeld() is { } type && CapabilityRule.IsCapability(type)
                && WorkOn(member).FirstOrDefault(work => work.Replaces || StartsWithAnObject(member)) is { } given && _browser.Value.Reads(member))
                Refuse(member, given, $"nothing sent says which {type.Name} it is");
        }
    }

    /// <summary>
    /// Whether the value <paramref name="member"/> holds crosses: not one the build refuses, nor a collection of the app's
    /// own the browser runs the code of, which crosses as a list with none. An object that holds one crosses, and keeps its
    /// own. Nor does one that keeps something to itself and that only code both sides run makes
    /// (<c>_cart ??= CartOf(_lines)</c> in <c>Build</c>): the browser makes it as the server did, from what crossed.
    /// </summary>
    public bool Crosses(ISymbol? member, ITypeSymbol? type)
    {
        if (member is null || type is null) return true;
        foreach (var state in _ownState.In(type))
        {
            if (LeftBelow(member, type, state) is { } below)
            {
                Refuse(member, below.Work, below.Told);
                return false;
            }

            if (Lost(member, type, state) is not { } why) continue;
            if (WorkOn(member).FirstOrDefault(why.IsLeftBy) is { } work)
            {
                Refuse(member, work, why.Told);
                return false;
            }

            if (_server.Value.MayWriteAny && MayBeWorkedOn(member)) Warn(member, why.Told);
            if (IsMadeOnBothSides(member) || state.Why == KeptReason.Listed && !IsKeptByAnObject(type, state.Owner)) return false;
        }

        return true;
    }

    /// <summary>
    /// Whether <paramref name="member"/> holds in the browser the object the component's own code put there, as the server's
    /// does: one no code of the server's gives another in place of. It is given what arrived itself, since what the
    /// component handed it to still points at it (<c>_shelf = new Shelf(_cart)</c>). So are the objects of a list whose
    /// makeup the server's code leaves as it was.
    /// </summary>
    public bool Stays(ISymbol? member, ITypeSymbol? type) => member is not null && type is not null && OwnState.IsAnObjectOrObjects(type)
        && !(_server.Value.MayWriteAny && MayBeWorkedOn(member))
        && !WorkOn(member).Any(work => work.Replaces || OwnState.IsARow(type) && (work.Taken is not null || work.Reached is null));

    /// <summary>Whether only code both sides run gives a member that starts with nothing its value.</summary>
    private bool IsMadeOnBothSides(ISymbol member) => StartsBare(member) && !WorkOn(member).Any(work => work.Replaces)
        && !(_server.Value.MayWriteAny && MayBeWorkedOn(member))
        && _onBothSides.Value.Work.Any(work => work.Replaces && Is(work.Member, member));

    /// <summary>Whether a collection of the app's own is held by objects of the app's alone, which keep the one they made. A
    /// record is a value, made anew from what arrived.</summary>
    private static bool IsKeptByAnObject(ITypeSymbol type, INamedTypeSymbol collection)
    {
        return !Holds(type) && OwnState.ReachedBy(type).Where(holder => OwnState.Shown(holder).Any(property => Holds(property.Type)))
            .All(holder => OwnState.IsAClassOfTheSource(holder) || OwnState.IsUnnamed(holder));

        bool Holds(ITypeSymbol held) => OwnState.CollectionsIn(held).Contains(collection, SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// What the server's code does to a value that may be of a class below the one it is held as, and what such a class
    /// keeps that the browser reads: a private field of its own, or, for one an object holds, a property the class it is
    /// held as has not got, which the wire leaves out.
    /// </summary>
    private (HeldWork Work, string Told)? LeftBelow(ISymbol member, ITypeSymbol type, KeptState state)
    {
        if (state.Why is not (KeptReason.Derived or KeptReason.Unnamed) || WorkOn(member).Count == 0) return null;
        var owner = state.Owner;
        var known = OwnState.IsUnnamed(owner) ? [] : _ownState.HiddenIn(owner);
        var isWrittenAsHeld = !SymbolEqualityComparer.Default.Equals(type, owner);
        foreach (var below in Below(owner).Where(Runs))
        {
            foreach (var hidden in _ownState.HiddenIn(below).Where(one => !known.Any(kept => Is(kept.Symbol, one.Symbol))))
                if (WorkThatLeaves(below, hidden) is { } found) return (found.Work, KeepsToItself(below, hidden, found.Reader));
            if (!isWrittenAsHeld) continue;
            foreach (var shown in OwnState.Shown(below).Where(one => OwnState.Shown(owner).All(property => property.Name != one.Name)))
                if (WorkThatLeaves(below, new HiddenMember(shown)) is { } found)
                    return (found.Work, $"{Article(below.Name)} crosses as the {owner.Name} it is held as, without '{shown.Name}', and '{found.Reader.Name}' reads it in the browser");
        }

        return null;

        (HeldWork Work, ISymbol Reader)? WorkThatLeaves(INamedTypeSymbol below, HiddenMember hidden) =>
            _browser.Value.ReaderOf(hidden) is { } reader && WorkOn(member).FirstOrDefault(work => _changes.MayLeaveBelow(work, below, hidden)) is { } work
                ? (work, reader) : null;
    }

    /// <summary>
    /// Refuses a Server Action whose answer is an object the browser cannot make again: one that keeps something to itself
    /// the browser reads, which its constructor does not make from what crosses, or one of a class nothing sent names.
    /// </summary>
    public void RefuseWhatIsLost(MethodDeclarationSyntax action, ITypeSymbol? answer)
    {
        if (answer is null) return;
        foreach (var state in _ownState.In(answer))
        {
            var owner = state.Owner;
            var why = state.Why switch
            {
                KeptReason.Unnamed when Runs(owner) => $"nothing sent says which {owner.Name} it is, and the browser calls it",
                KeptReason.Listed when Runs(owner) => IsAList(owner),
                KeptReason.Derived when AsksWhich(owner) is { } asked && !_made.IsAnsweredBy(action, owner) => AsksWhichOf(owner, asked),
                KeptReason.Hides when Runs(owner) => state.Hidden
                    .Where(hidden => !ConstructionOf(owner).Makes(hidden.Symbol, isRebuilt: true, isMadeInPlace: _made.IsAnsweredBy(action, owner), isLeftSo: true))
                    .Select(hidden => _browser.Value.ReaderOf(hidden) is { } reader ? KeepsToItself(owner, hidden, reader) : null)
                    .FirstOrDefault(told => told is not null),
                _ => null,
            };
            if (why is null) continue;
            _report(action.ReturnType, ConversionSeverity.Error,
                $"'{action.Identifier.ValueText}' answers with what the browser cannot make again: {why}. "
                + "Answer with a record of what the page needs, and make the object from it in the browser.");
            return;
        }
    }

    private static string IsAList(INamedTypeSymbol owner) =>
        $"{Article(owner.Name)} crosses as the list of its items, and the browser calls what the class declares";

    private static string AsksWhichOf(INamedTypeSymbol owner, ISymbol asked) =>
        $"nothing sent says which {owner.Name} it is, and '{asked.Name}' depends on it in the browser";

    private static string KeepsToItself(INamedTypeSymbol owner, HiddenMember hidden, ISymbol reader) =>
        $"{Article(owner.Name)} keeps '{hidden.Symbol.Name}' to itself, and '{reader.Name}' reads it in the browser";

    /// <summary>What the browser misses of a value of <paramref name="state"/>'s type, as the message tells it, and which
    /// work on the member leaves it so; null where the browser misses nothing.</summary>
    private (string Told, Func<HeldWork, bool> IsLeftBy)? Lost(ISymbol member, ITypeSymbol type, KeptState state)
    {
        var owner = state.Owner;
        switch (state.Why)
        {
            // What a method of an interface did is in the object, whose class nothing here says.
            case KeptReason.Unnamed when Runs(owner):
                return ($"nothing sent says which {owner.Name} it is, and the browser calls it",
                    work => _changes.MayGive(work, owner, _ => false) || _changes.MayCall(work, owner, _ => true));
            case KeptReason.Listed when Runs(owner):
                return (IsAList(owner), work => !IsKeptByAnObject(type, owner) || _changes.MayGive(work, owner, _ => false) || _changes.MayCall(work, owner, _ => true));
            case KeptReason.Derived when AsksWhich(owner) is { } asked:
                return (AsksWhichOf(owner, asked),
                    work => _changes.MayGive(work, owner, given => _made.IsGivenBy(given, owner))
                        || _changes.MayCall(work, owner, called => Below(owner).Any(below => below.Chain(_compilation).OverridesOf(called).Any())));
            case KeptReason.Hides when Runs(owner):
                var read = state.Hidden.Select(hidden => (Hidden: hidden, Reader: _browser.Value.ReaderOf(hidden)))
                    .Where(pair => pair.Reader is not null).ToList();
                if (read.Count == 0) return null;
                var left = read.FindIndex(pair => WorkOn(member).Any(work => IsLeft(work, pair.Hidden)));
                var (kept, reader) = read[Math.Max(left, 0)];
                return (KeepsToItself(owner, kept, reader!), work => IsLeft(work, kept));
            default:
                return null;
        }

        // The browser has the object the component's constructor left there, which the server's code put another in place of.
        bool IsLeft(HeldWork work, HiddenMember hidden) => _changes.MayLeave(work, owner, hidden, given => IsMade(given, hidden, StartsBare(member))
            && !StartingWorkOn(member).Any(start => !start.Replaces && _changes.MayLeave(start, owner, hidden, made => IsMade(made, hidden, isRebuilt: false))));

        bool IsMade(HeldWork given, HiddenMember hidden, bool isRebuilt) =>
            ConstructionOf(owner).Makes(hidden.Symbol, isRebuilt, isMadeInPlace: _made.IsGivenBy(given, owner),
                isLeftSo: WorkOn(member).All(work => work.Replaces));
    }

    private Construction ConstructionOf(INamedTypeSymbol type) => _constructions.TryGetValue(type, out var known)
        ? known : _constructions[type] = new Construction(type, _compilation, _changes, _outside);

    /// <summary>What the server's code does to the object a member holds, less what only asks it something.</summary>
    private IReadOnlyList<HeldWork> WorkOn(ISymbol member) => _workOn.TryGetValue(member.OriginalDefinition, out var known) ? known
        : _workOn[member.OriginalDefinition] = _server.Value.Work
            .Where(work => Is(work.Member, member) && _changes.MayChange(work)).ToList();

    /// <summary>What the component's constructors do to the object a member holds.</summary>
    private IEnumerable<HeldWork> StartingWorkOn(ISymbol member) => _starts.Value.Work.Where(work => Is(work.Member, member) && _changes.MayChange(work));

    private static bool Is(ISymbol one, ISymbol other) => SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, other.OriginalDefinition);

    /// <summary>Whether code outside the component can reach what a member holds, which it cannot of a private one.</summary>
    private bool MayBeWorkedOn(ISymbol member) => member is not IParameterSymbol
        && (member.DeclaredAccessibility != Accessibility.Private || _inReach.Value.Work.Any(work => Is(work.Member, member) && _changes.MayChange(work)));

    /// <summary>Whether a member the component's code runs without a prefetch starts with nothing in it: a null, or an empty
    /// collection. The browser then makes what it holds from what arrived.</summary>
    private bool StartsBare(ISymbol member) => member is not IParameterSymbol
        && member is not IPropertySymbol { SetMethod.DeclaredAccessibility: Accessibility.Public or Accessibility.Internal }
        && StartsOf(member).All(start => IsBare(start, member.TypeHeld())) && StartingWorkOn(member).All(work => work.Replaces);

    private bool StartsWithAnObject(ISymbol member) => StartsOf(member).Any(start => start is BaseObjectCreationExpressionSyntax);

    /// <summary>What a member's initializer and the component's constructors give it.</summary>
    private IEnumerable<ExpressionSyntax> StartsOf(ISymbol member)
    {
        foreach (var start in MemberStarts.InitializerOf(member)) yield return start;
        foreach (var work in StartingWorkOn(member).Where(work => work.Replaces))
            if (work.At is AssignmentExpressionSyntax given) yield return given.Right;
            else if ((work.At as ExpressionSyntax ?? (work.At as ArgumentSyntax)?.Expression) is { } other) yield return other;
    }

    private static bool IsBare(ExpressionSyntax start, ITypeSymbol? held) => start switch
    {
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure => IsBare(sure.Operand, held),
        LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression } => true,
        CollectionExpressionSyntax list => list.Elements.Count == 0,
        // `new()` of a list holds no item, and of a class of the app's it is an object the browser holds.
        BaseObjectCreationExpressionSyntax { Initializer: null } made => made.ArgumentList is not { Arguments.Count: > 0 }
            && held is INamedTypeSymbol named && BoundaryShape.IsPlatform(named) && OwnState.IsACollection(named),
        _ => false,
    };

    private void Refuse(ISymbol member, HeldWork work, string why) => _report(work.At, ConversionSeverity.Error,
        $"'{work.Method.Name}' works on '{member.Name}', and what it does there stays on the server: {why}, so the browser makes its own. "
        + "Keep what was loaded in a field of its own, and make the object from it where both sides run, in 'Build' "
        + $"with '{member.Name} ??= …' once it is there, in one that starts null: a component the server never loaded is built with its defaults.");

    private void Warn(ISymbol member, string why)
    {
        if (member.ReadDeclarations().FirstOrDefault()?.GetSyntax() is { } declared)
            _report(declared, ConversionSeverity.Warning,
                $"The server hands '{_chain.Types[0].Name}' to code this build does not read, which may work on '{member.Name}', and what it does there "
                + $"may stay on the server: {why}. Keep what is loaded in a field of its own, and make the object from it in 'Build'.");
    }

    private static string Article(string name) => $"{(name.Length > 0 && "AEIOU".Contains(name[0]) ? "an" : "a")} {name}";
}
