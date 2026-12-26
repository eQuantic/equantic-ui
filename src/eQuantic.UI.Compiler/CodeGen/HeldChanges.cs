using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What work on an object leaves in it that the wire does not say (#2922), read from the source of each method the work
/// runs: whether it changes the object at all, and whether it leaves one of the fields its class keeps to itself with
/// other than what the browser's own object holds there.
/// <para>
/// Of a method the build has no source of, .NET's own changes a collection where its name says so, and any other may
/// change what it is handed.
/// </para>
/// </summary>
internal sealed class HeldChanges(Compilation compilation, OutsideReads outside)
{
    /// <summary>What each method was read to do, by the type of the object it is called on, whose overrides it calls, and
    /// by the parameter the object is handed as, or the method itself.</summary>
    private readonly Dictionary<INamedTypeSymbol, Dictionary<ISymbol, MemberWrites>> _readAs = new(SymbolEqualityComparer.Default);
    /// <summary>The methods, and the parameters, being followed: one that calls itself changes what the rest of it does.</summary>
    private readonly HashSet<ISymbol> _asked = new(SymbolEqualityComparer.Default);
    /// <summary>What the setters of each class give besides the field their property answers with.</summary>
    private readonly Dictionary<INamedTypeSymbol, IReadOnlyList<GivenBeside>> _besides = new(SymbolEqualityComparer.Default);

    /// <summary>Whether what a method does to an object is a change of it, which a call that answers may not be.</summary>
    public bool MayChange(HeldWork work) => work switch
    {
        { Called: null } => true,
        { Taken: not null } => Follows(work.Taken, () => WorkOnWhatItTakes(work) is not { } inner || inner.Any(MayChange)),
        { Called.IsStatic: true } => false,
        _ => Follows(work.Called, () => Unread(work.Called) ?? DoesAny(work.Called, work.Called.ContainingType, MayChange)),
    };

    /// <summary>Whether <paramref name="work"/> may put another value of <paramref name="owner"/> where the member holds one,
    /// rather than work on the one it has, but for one <paramref name="isKnown"/> says all of.</summary>
    public bool MayGive(HeldWork work, INamedTypeSymbol owner, Func<HeldWork, bool> isKnown)
    {
        if (work.Taken is { } taken)
            return Follows(taken, () => WorkOnWhatItTakes(work) is not { } inner || inner.Any(one => MayChange(one) && MayGive(one, owner, isKnown)));
        return (work.Replaces || work.Reached is not { } reached || !IsOf(reached, owner) && MayReach(reached, owner)) && !isKnown(work);
    }

    /// <summary>Whether <paramref name="work"/> calls a method of <paramref name="owner"/> that <paramref name="asked"/> names.</summary>
    public bool MayCall(HeldWork work, INamedTypeSymbol owner, Func<IMethodSymbol, bool> asked) => work.Taken is { } taken
        ? Follows(taken, () => WorkOnWhatItTakes(work)?.Any(one => MayChange(one) && MayCall(one, owner, asked)) == true)
        : work.Reached is IMethodSymbol called && IsOf(called, owner) && asked(called);

    /// <summary>
    /// Whether <paramref name="work"/> may leave <paramref name="hidden"/>, which a value of <paramref name="owner"/>
    /// keeps, with other than what the browser's object holds. That is the one its constructor made where the work is done
    /// to that one, and one made there where the work puts another in its place, which holds what construction gives it
    /// (<paramref name="isMade"/>).
    /// </summary>
    public bool MayLeave(HeldWork work, INamedTypeSymbol owner, HiddenMember hidden, Func<HeldWork, bool> isMade)
    {
        if (work.Taken is { } taken)
            return Follows(taken, () => WorkOnWhatItTakes(work) is not { } inner || inner.Any(one => MayLeave(one, owner, hidden, isMade)));
        if (work is not { Replaces: false, Reached: { } reached } || !IsOf(reached, owner)) return MayGive(work, owner, isMade);
        return AsOf(reached, owner) switch
        {
            IPropertySymbol property => MayLeave(property, owner, hidden),
            IMethodSymbol called => Follows(called, () => Unread(called) ?? DoesAny(called, owner,
                work => MayChange(work) && (Is(work.Member, hidden.Symbol) || IsLeftBehind(work)))),
            var member => Is(member, hidden.Symbol) || IsLeftBehind(work with { Member = member }),
        };

        bool IsLeftBehind(HeldWork work) => LeavesBehind(work, owner).Any(left => Is(left, hidden.Symbol));
    }

    /// <summary>Whether <paramref name="work"/>, done to a value held as a base of <paramref name="below"/>, may leave what a
    /// value of that class keeps: <c>if (_card is ParcelCard parcel) parcel.Weigh(3)</c>.</summary>
    public bool MayLeaveBelow(HeldWork work, INamedTypeSymbol below, HiddenMember hidden) => work.Taken is { } taken
        ? Follows(taken, () => WorkOnWhatItTakes(work)?.Any(one => MayLeaveBelow(one, below, hidden)) == true)
        : work is { Replaces: false, Reached: { } reached } && IsOf(reached, below) && MayLeave(work, below, hidden, _ => false);

    /// <summary>
    /// What the browser's object is left with that the server's is not, where <paramref name="work"/> changes the field a
    /// property answers with and does not go through the property: <c>Rename(name) =&gt; _name = name</c>, beside
    /// <c>set { _name = value; _dirty = true; }</c>. The browser gives what arrived through the setter, which marks the object.
    /// </summary>
    public IEnumerable<ISymbol> LeavesBehind(HeldWork work, INamedTypeSymbol owner)
    {
        if (!_besides.TryGetValue(owner, out var known)) known = _besides[owner] = [.. OwnState.Shown(owner).SelectMany(GivenBesideTheField)];
        return known.Where(beside => Is(beside.Field, work.Member) && !Is(beside.Setter, work.Method)).Select(beside => beside.Member);

        IEnumerable<GivenBeside> GivenBesideTheField(IPropertySymbol property) =>
            property.SetMethod is { } setter && OwnState.FieldBehind(property) is { Field: var field } && !Is(field, property)
                ? ReadAs(setter, owner, reading => reading.Read(setter)).Work
                    .Where(given => !Is(given.Member, field) && MayChange(given) && !IsTheStart(given))
                    .Select(given => new GivenBeside(field, setter, given.Member.OriginalDefinition))
                : [];
    }

    /// <summary>Whether a set of <paramref name="property"/>, or a change of what it holds, leaves <paramref name="hidden"/>
    /// as nothing sent says. The browser gives a property the wire carries what arrived, through the same setter.</summary>
    private bool MayLeave(IPropertySymbol property, INamedTypeSymbol owner, HiddenMember hidden)
    {
        IMethodSymbol? setter = null;
        for (var at = property; at is not null; at = at.OverriddenProperty)
        {
            if (Is(at, hidden.Symbol)) return true;
            setter ??= at.SetMethod;
        }

        if (setter is null) return false;
        var shown = OwnState.Shown(owner);
        var isGiven = property.SetMethod is not null && shown.Any(one => one.Name == property.Name);
        return DoesAny(setter, owner, work => MayChange(work)
            && (Is(work.Member, hidden.Symbol) && !(isGiven && IsOfOneGiven(work.Method) && IsGivenAgain(work))
                || LeavesBehind(work, owner).Any(left => Is(left, hidden.Symbol))));

        // The setter of a property the wire says nothing of runs where another calls it, which may be under a condition.
        bool IsOfOneGiven(IMethodSymbol method) => Is(method, setter) || shown.Any(one => Is(one.SetMethod, method));
    }

    /// <summary>
    /// Whether the browser's object holds what <paramref name="work"/> left, once its setter was given what arrived: a
    /// setter's assignment of what it works out from the value it takes and from nothing the object holds
    /// (<c>_upper = value.ToUpperInvariant()</c>), or of what the member starts with. Any other constant
    /// (<c>_dirty = true</c>) says the setter ran, which a value the object holds already does not make it do again, and
    /// one under a condition (<c>if (value.Length > _longest.Length) _longest = value;</c>) depends on what was given before.
    /// </summary>
    public bool IsGivenAgain(HeldWork work) => work is
        {
            Replaces: true,
            Method.MethodKind: MethodKind.PropertySet,
            At: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Right: var given } set,
        }
        && AlwaysRuns(set) && compilation.ModelOf(given.SyntaxTree) is { } model && !outside.In(given)
        && !given.DescendantNodesAndSelf().Any(node => SaysMoreThanTheValue(node, model))
        && (IsTheStart(work) || given.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name =>
            model.GetSymbolInfo(name).Symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.PropertySet } }));

    /// <summary>Whether an accessor that runs always comes to <paramref name="set"/>: under no condition, in no loop, and past
    /// no way out. A <c>throw</c> leaves the object as it was.</summary>
    private static bool AlwaysRuns(AssignmentExpressionSyntax set) => set.FirstAncestorOrSelf<AccessorDeclarationSyntax>() is { } accessor
        && set.Ancestors().TakeWhile(outer => outer != accessor).All(outer => outer is ExpressionStatementSyntax or BlockSyntax or LockStatementSyntax or ArrowExpressionClauseSyntax
            or ParenthesizedExpressionSyntax or AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression })
        && !accessor.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .Any(node => node is ReturnStatementSyntax or GotoStatementSyntax && node.SpanStart < set.SpanStart);

    /// <summary>Whether <paramref name="work"/> gives a member what it starts with.</summary>
    private bool IsTheStart(HeldWork work) =>
        work is { Replaces: true, At: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Right: var given } }
        && MemberStarts.IsTheStartOf(work.Member, given, compilation);

    private static bool SaysMoreThanTheValue(SyntaxNode node, SemanticModel model) => node switch
    {
        InstanceExpressionSyntax or AnonymousFunctionExpressionSyntax or FieldExpressionSyntax => true,
        IdentifierNameSyntax => model.GetSymbolInfo(node).Symbol switch
        {
            ILocalSymbol or IFieldSymbol { IsConst: false } => true,
            IPropertySymbol or IMethodSymbol { IsStatic: false } => model.GetSymbolInfo(node).Symbol is { } named && IsWritten(named),
            _ => false,
        },
        _ => false,
    };

    /// <summary>Whether what the work names of an object may give a value of <paramref name="owner"/>, further in, another state.</summary>
    private bool MayReach(ISymbol reached, INamedTypeSymbol owner) => reached is IMethodSymbol called
        ? Follows(called, () => Unread(called) ?? DoesAny(called, called.ContainingType, work => Holds(work.Member, owner) && MayChange(work)))
        : Holds(reached, owner) || reached is IPropertySymbol { SetMethod: { } setter } && DoesAny(setter, setter.ContainingType, work => Holds(work.Member, owner) && MayChange(work));

    private static bool Holds(ISymbol member, INamedTypeSymbol owner) =>
        member.TypeHeld() is { } type && OwnState.ReachedBy(type).Any(at => Is(at, owner));

    /// <summary>Whether a value of <paramref name="owner"/> has <paramref name="member"/>, which an interface or a base may declare.</summary>
    private static bool IsOf(ISymbol member, INamedTypeSymbol owner) =>
        OwnState.ChainOf(owner).Concat(owner.AllInterfaces).Any(at => Is(at, member.ContainingType));

    /// <summary>The member a value of <paramref name="owner"/> answers <paramref name="member"/> with.</summary>
    private static ISymbol AsOf(ISymbol member, INamedTypeSymbol owner)
    {
        if (member.ContainingType.TypeKind != TypeKind.Interface)
            return new ComponentChain(owner).OverridesOf(member).FirstOrDefault() ?? member;
        var contract = owner.AllInterfaces.SelectMany(face => face.GetMembers(member.Name)).FirstOrDefault(declared => Is(declared, member));
        return contract is null ? member : owner.FindImplementationForInterfaceMember(contract) ?? member;
    }

    /// <summary>Whether a method, called on a value of <paramref name="on"/>, does any work of the kind asked, through the
    /// setters and the methods it calls.</summary>
    private bool DoesAny(IMethodSymbol method, INamedTypeSymbol on, Func<HeldWork, bool> asked)
    {
        var writes = ReadAs(method, on, reading => reading.Read(method));
        return writes.MayWriteAny || writes.Work.Any(asked);
    }

    /// <summary>What a method does to the object it takes; null where nothing says: an interface's method, an abstract
    /// class's, a delegate, and one the build has no source of.</summary>
    private IEnumerable<HeldWork>? WorkOnWhatItTakes(HeldWork work) => work is { Called: { IsAbstract: false } called, Taken: { } taken } && IsWritten(called)
        ? ReadAs(taken, called.ContainingType, reading => reading.ReadFor(called, taken)).Work.Where(inner => Is(inner.Member, taken))
        : null;

    private MemberWrites ReadAs(ISymbol asked, INamedTypeSymbol type, Action<MemberWrites> read)
    {
        if (!_readAs.TryGetValue(type, out var onType)) onType = _readAs[type] = new(SymbolEqualityComparer.Default);
        if (onType.TryGetValue(asked.OriginalDefinition, out var known)) return known;
        var writes = onType[asked.OriginalDefinition] = new MemberWrites(new ComponentChain(type), compilation);
        read(writes);
        return writes;
    }

    private bool Follows(ISymbol asked, Func<bool> answer)
    {
        if (!_asked.Add(asked.OriginalDefinition)) return false;
        try
        {
            return answer();
        }
        finally
        {
            _asked.Remove(asked.OriginalDefinition);
        }
    }

    private static bool Is(ISymbol? one, ISymbol? other) => SymbolEqualityComparer.Default.Equals(one?.OriginalDefinition, other?.OriginalDefinition);

    private static bool IsWritten(ISymbol member) => member.ContainingType is { } type && type.Locations.Any(location => location.IsInSource);

    /// <summary>What a method the build has no source of does to what it is called on; null for one it reads.</summary>
    private static bool? Unread(IMethodSymbol method) =>
        IsWritten(method) ? null : IsAnObjectOfALibrarys(method.ContainingType) || ChangesACollection(method.Name) && !AnswersAnother(method.ContainingType);

    /// <summary>Whether <paramref name="type"/> is a class of the SDK's or of a package's, whose method may change it and
    /// answer besides: a form's <c>Validate()</c>. A record and a struct answer another with the change made.</summary>
    private static bool IsAnObjectOfALibrarys(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsRecord: false } && !BoundaryShape.IsPlatform(type);

    /// <summary>Whether the methods of a type of .NET's leave their object as it was, whatever their names: a text's
    /// <c>Remove</c>, a date's <c>Add</c>, an immutable list's.</summary>
    private static bool AnswersAnother(INamedTypeSymbol type) => type.IsValueType || type.SpecialType == SpecialType.System_String
        || type.ContainingNamespace?.ToDisplayString() == "System.Collections.Immutable";

    /// <summary>The methods of .NET's collections that change one, one that answers besides among them.</summary>
    public static bool ChangesACollection(string name) =>
        name is "Add" or "TryAdd" or "AddRange" or "AddFirst" or "AddLast" or "AddBefore" or "AddAfter" or "Insert" or "InsertRange"
            or "Remove" or "RemoveAt" or "RemoveAll" or "RemoveRange" or "RemoveWhere" or "TryRemove" or "Clear" or "Push" or "Pop"
            or "TryPop" or "Enqueue" or "Dequeue" or "TryDequeue" or "EnqueueDequeue" or "GetOrAdd" or "AddOrUpdate" or "UnionWith"
            or "IntersectWith" or "ExceptWith" or "SymmetricExceptWith" or "Sort" or "Reverse" or "SetValue";
}
