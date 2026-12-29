using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The HOST-ONLY fence, as one question asked from every place a client can name a symbol.
///
/// <para>
/// eqc routes the whole <c>eQuantic.UI.Primitives</c> namespace to <c>@equantic/runtime</c> without
/// an attribute per type — that is what lets the shared vocabulary work — and the routing is a
/// NAMESPACE test. So a framework symbol the runtime deliberately ships no twin for is routed as
/// readily as the rest: the reference compiles, emits, and dies at hydration on "does not provide an
/// export named", while SSR keeps answering 200 with correct markup. <c>RouteValues</c> shipped that
/// way and took a page down.
/// </para>
///
/// <para>
/// TWO levels, because the fence is needed at both and one without the other is a hole. A TYPE
/// marked <c>[ServerOnly]</c> never crosses at all (<c>FaceResolution</c>, <c>ComponentBoundary</c>).
/// A METHOD marked <c>[ServerOnly]</c> on a type that DOES cross fences just itself
/// (<c>FaceName.Usable</c>, beside a <c>FaceName.IsWellFormed</c> the runtime does export) — and a
/// type-only check accepts the containing type as provided and waves the member through.
/// </para>
///
/// <para>
/// One function, asked from EVERY branch that can return a name — and counting them is the whole
/// difficulty. There are SEVEN: a qualified call, a static member READ, an unqualified call through
/// <c>using static</c>, a method GROUP passed as a delegate, a CONSTRUCTION, an OPERATOR, and an
/// EXTENSION reached on its receiver, its call or its group, which names its home
/// (<c>InvocationStrategy.ExtensionHome</c>). Each returns early on its own path, so each had to be
/// told, and every version of this fence has guarded some of them while reading like protection
/// for all. <c>ComponentBoundary.Contained</c> compiled while <c>ComponentBoundary.ClearContained()</c>
/// did not; <c>using static</c> compiled while a qualified call did not; <c>Matrix2D.Identity</c> was
/// stopped while <c>new Matrix2D(…)</c> two lines above it was not; and <c>curve.Ease(t)</c> compiled
/// while <c>CurveEvaluator.Ease(curve, t)</c> did not, because the receiver crosses (#518).
/// </para>
/// <para>
/// The OPERATOR branch is the one whose absence failed SILENTLY rather than loudly, and it is worth
/// stating separately for that reason. JavaScript cannot overload an operator, so an unfenced
/// framework <c>+</c> emits JavaScript's own: two objects concatenate into
/// <c>"[object Object][object Object]"</c> and <c>a * 2</c> is <c>NaN</c>, in a page that compiled,
/// rendered on the server and looked right. Every other branch at least took the page down.
/// </para>
/// <para>
/// A new branch that returns a name owes this call.
/// </para>
/// <para>
/// The same question covers what .NET keeps on the host (<see cref="ServerPlatform"/>): a member of
/// <c>System.IO</c>, of the networking, threading and interop namespaces, is refused at the site that
/// writes it, with the code that names its API (EQ2102–EQ2107, EQ2112). So what is checked is what the
/// module holds, stateless and stateful components and every class a page reaches alike, and a
/// <c>[ServerAction]</c>'s body or a <c>[ServerOnly]</c> member, which no module holds, is never
/// asked (#816).
/// </para>
/// <para>
/// A TYPE of source answers by one rule wherever it is declared, the app or a project it references:
/// the build writes no module for it when it, or a type it is declared in, never crosses
/// (<see cref="ReportIfKeptOut"/>), asked where client code writes its name. The app's own top-level
/// <c>[ServerOnly]</c> class was the case left out: the fence said nothing of a type this compilation
/// declares, so <c>Vault.Key()</c> was written as a call on a class nothing wrote (#823).
/// </para>
/// <para>
/// A <c>[ServerOnly]</c> method reaches no twin, whatever type declares it, and a call can reach one
/// without naming it: through the interface member it implements, or the method it overrides, which
/// carry no attribute. <c>((IShape)new Circle()).Area()</c> built, and the browser threw a TypeError
/// where .NET answered. Such a call is refused where it is written, naming the method
/// (<see cref="ServerOnlyContracts"/>), and a call that can reach no such method is not.
/// </para>
/// </summary>
internal static class HostOnlySymbolExtensions
{
    /// <summary>
    /// Carries <c>[ServerOnly]</c> itself — a type, a single member, or something it OVERRIDES.
    /// <para>
    /// The override walk is not a convenience. A call resolves to the symbol on the RECEIVER's
    /// type, so `node.Accept(…)` on a `Text` binds to `Text.Accept` and never sees the attribute on
    /// `VisualNode.Accept` — the fence would have to be repeated on all 39 implementations, and the
    /// fortieth would forget. One declaration, and the overrides inherit it.
    /// </para>
    /// </summary>
    internal static bool IsHostOnly(this ISymbol symbol)
    {
        for (var current = symbol; current is not null; current = Overridden(current))
            if (current.GetAttributes().Any(a => a.AttributeClass?.Name == "ServerOnlyAttribute"))
                return true;
        // An interface's mark holds for whoever implements it, as an override inherits its base's. A library says it of
        // a property on the property's accessors, the only place C# takes the mark; one of source is refused where it is
        // declared (EQ2019).
        return symbol switch
        {
            IMethodSymbol method => ServerContract.IsFulfilledBy(method),
            IPropertySymbol property => !property.Locations.Any(location => location.IsInSource)
                && (IsMarked(property.GetMethod) || IsMarked(property.SetMethod)),
            _ => false,
        };

        static bool IsMarked(IMethodSymbol? accessor) => accessor is not null && ServerContract.IsMarked(accessor);

        // ORIGINAL DEFINITION first. At a call site a generic method is the CONSTRUCTED symbol
        // (`Accept<int, int>`), and a constructed method overrides nothing — `OverriddenMethod` is
        // null there, so the walk stopped at the first step and the fence passed. Measured: with a
        // `VisualNode` receiver it reported, with a `Text` receiver it did not, and the only
        // difference is which symbol the call binds to.
        static ISymbol? Overridden(ISymbol symbol) => symbol.OriginalDefinition switch
        {
            IMethodSymbol method => method.OverriddenMethod,
            IPropertySymbol property => property.OverriddenProperty,
            IEventSymbol @event => @event.OverriddenEvent,
            _ => null,
        };
    }

    /// <summary>
    /// Reports and returns true when <paramref name="symbol"/> may not be named from client code: it
    /// is marked <c>[ServerOnly]</c> itself, a call through it may reach a <c>[ServerOnly]</c> method
    /// (<see cref="ServerOnlyContracts"/>), it belongs to an API only a server has
    /// (<see cref="ServerPlatform"/>), or the metadata type it is declared on is marked
    /// <c>[ServerOnly]</c>. The type of a symbol declared in source is the kept-out rule's
    /// (<see cref="ReportIfKeptOut"/>), asked where the code names it, so one site says it once.
    /// <para>
    /// <paramref name="through"/> is the type the member was reached THROUGH, where the call site
    /// has a receiver to ask about. A host-only type fences the members a component could only
    /// reach by naming it — <c>FaceResolution.Unresolved</c> — and that is the whole of what the
    /// type-level test meant while every host-only type was a sealed utility. A host-only BASE is
    /// the case it did not foresee: <c>SingleChildNode</c> is fenced because the runtime exports no
    /// twin for the TYPE, while the <c>Child</c> it declares is inherited by twenty nodes that are
    /// client-visible, each with a twin carrying that child. Fencing the type there fenced
    /// <c>pressable.Child</c> too, which compiled on the release before and names nothing the
    /// runtime lacks — measured, not reasoned: the probe reported
    /// <c>'…SingleChildNode.Child' is HOST ONLY</c> and told the reader to move an ordinary read
    /// into a <c>[ServerAction]</c>.
    /// </para>
    /// <para>
    /// So the type-level test asks where the member was reached from. A member carrying the
    /// attribute ITSELF is unaffected and still reports through any receiver — that is
    /// <c>VisualNode.Accept</c> on a <c>Text</c>, and it is checked FIRST here for that reason.
    /// </para>
    /// </summary>
    internal static bool ReportIfHostOnly(this ISymbol symbol, SyntaxNode node, ConversionContext context,
        ITypeSymbol? through = null)
    {
        var declaring = symbol.ContainingType;
        if (declaring is null) return false;
        node = WhereWritten(node, context);
        // The MEMBER first, whoever declares it. A member marked [ServerOnly] is refused where
        // client code names it, this compilation's own included: a twin leaves such a method out,
        // so a call to it from the component's own Build was written as a call to a member the twin
        // does not have, with no diagnostic (found in review of #827).
        if (symbol.IsHostOnly()) return Report(declaring, symbol.Name, node, context);
        // A contract such a member fulfils: the call binds to a member that carries no attribute, and
        // may reach, in the browser, the one the twin leaves out (#816).
        if (symbol.ReportIfFulfilledOnTheServer(node, context, through)) return true;
        // What .NET keeps on the host, whatever the call goes through (#816).
        if (declaring.ReportIfServerPlatform(node, context)) return true;
        if (symbol.ReportIfExceptionWithNoModule(declaring, node, context)) return true;
        // A type of source, this compilation's or a referenced project's, is refused where its name
        // is written (ReportIfKeptOut), never here as well: a page that named a referenced project's
        // [ServerOnly] class was told twice, once at the class and once at its member (#823). What no
        // name is written for is a value of it, whose member is asked here.
        if (declaring.Locations.Any(location => location.IsInSource))
            return symbol.ReportIfReadOffAKeptOutValue(declaring, node, context, through);
        if (!declaring.IsHostOnly()) return false;
        if (ReachedThroughAClientVisibleType(through)) return false;
        return Report(declaring, symbol.Name, node, context);
    }

    /// <summary>
    /// A member an app's exception class declares, reached in a host with no project's compilation, a
    /// snippet compiled on its own. The module rule has no chain of bases to read there, so such a class
    /// gets no module: a construction of it is the runtime's exception (<see cref="Strategies.ExceptionTypes.HasTwin(ITypeSymbol?, ConversionContext)"/>),
    /// thrown and caught by its type, and what the class declares is nowhere. <c>Failure.Count++</c>
    /// named a class nothing wrote, <c>f.Code</c> read nothing and <c>f.Describe()</c> was not a function
    /// (#754). What the runtime's exception carries is inherited, and declared by .NET's type.
    /// </summary>
    private static bool ReportIfExceptionWithNoModule(this ISymbol symbol, INamedTypeSymbol declaring, SyntaxNode node, ConversionContext context)
    {
        if (context.HasProjectCompilation || symbol is IMethodSymbol { MethodKind: MethodKind.Constructor }
            || !Strategies.ExceptionTypes.HasTwin(declaring))
            return false;
        return Refuse(node, "EQ2010",
            $"'{declaring.ToDisplayString()}.{symbol.Name}' has no module in a snippet compiled on its own: an exception class is "
            + "written as a class where the build has the project's compilation, and here it is the runtime's exception. "
            + "Build the project, or keep the value where the runtime's exception carries it, in its message.", context);
    }

    /// <summary>
    /// The member was read off something whose own type is not fenced — so the component named a
    /// node, not the shape behind it. A null receiver type (a static access, or a model that cannot
    /// answer) keeps the fence exactly as it was.
    /// <para>
    /// It does NOT also test that the receiver differs from the fenced type, which the first version
    /// did: a receiver that IS the fenced type is host-only, so the second clause already decided
    /// every case the first could have. Measured by removing it — both tests stayed green, which is
    /// the definition of a branch that never decides.
    /// </para>
    /// </summary>
    private static bool ReachedThroughAClientVisibleType(ITypeSymbol? through) =>
        through is not null && !through.IsHostOnly();

    /// <summary>
    /// The node a refusal is told at: the one the source writes. The conversion rewrites the tail of a
    /// conditional access before any strategy translates it, so <c>info?.Exists</c> reaches the fence as
    /// a rewritten read, which has no place in the file, and its refusal was told at the first line.
    /// </summary>
    private static SyntaxNode WhereWritten(SyntaxNode node, ConversionContext context) =>
        context.SemanticHelper.Original(node);

    /// <summary>
    /// Reports and returns true when a call bound to <paramref name="symbol"/>, an interface member or a
    /// method that can be overridden, may reach a <c>[ServerOnly]</c> method of a type that crosses,
    /// which that type's twin leaves out (<see cref="ServerOnlyContracts"/>). The call is made on
    /// <paramref name="through"/> where it has a receiver, and on the type its code is declared in where
    /// it is bare. A call of <c>base</c> dispatches to nothing: it runs the base's own method, which the
    /// base's twin holds. A read or a write of a property or an indexer is asked too: a type that crosses may take one
    /// from an interface that stays on the server (#3190).
    /// </summary>
    internal static bool ReportIfFulfilledOnTheServer(this ISymbol symbol, SyntaxNode node, ConversionContext context,
        ITypeSymbol? through)
    {
        if (symbol is not (IMethodSymbol or IPropertySymbol) || CallsTheBase(node)) return false;
        if ((context.ProjectCompilation ?? context.SemanticModel?.Compilation) is not { } build) return false;
        var members = ServerOnlyContracts.FulfilledOnTheServer(symbol, () => through ?? TypeOfThis(node, context), build);
        if (members.Count == 0) return false;
        return Refuse(WhereWritten(node, context), "EQ2010",
            FulfilledOnTheServerMessage(ServerOnlyContracts.NameOf(symbol), ServerOnlyContracts.NameOf(symbol.OriginalDefinition), members), context);
    }

    /// <summary>
    /// Reports and returns true when an INSTANCE member of a type of source the build writes no module for
    /// is read off a value of it: no twin holds the member, and the value's position names no type (a
    /// component's field and parameter are annotated <c>any</c>, a cast is the value), so the rule that
    /// refuses the type where its name is written (<see cref="ReportIfKeptOut"/>) never meets it.
    /// <c>ledger.Describe()</c> over a parameter was written as <c>ledger.describe()</c>, a method
    /// nothing defines; a referenced project's type was refused here, at the type level, until #823 made
    /// every type of source the kept-out rule's (Copilot's review of #944).
    /// <para>
    /// A member reached through a type that crosses is free, as one a host-only base declares is
    /// (<see cref="ReachedThroughAClientVisibleType"/>), unless that type derives from the class that stays, which no module can
    /// (<see cref="TwinBase.RefusalOf"/>, #3190): what the wire carries is there all the same, and the rest is nowhere. So is one whose receiver holds a refusal
    /// already: <c>new Ledger().Total</c> is told once, at the construction. A static member is reached
    /// through the type's name, which the kept-out rule refuses, and an extension member is no member of
    /// the type.
    /// </para>
    /// <para>
    /// Asked by itself where C# reaches the member and the code writes no name of it: an indexer, a list pattern's
    /// too, a record's own <c>Deconstruct</c>, the <c>ToString</c> an interpolation calls, and a call a lowering of its
    /// own writes, <c>ledger.ToString()</c> among them.
    /// </para>
    /// </summary>
    internal static bool ReportIfReadOffAKeptOutValue(this ISymbol symbol, SyntaxNode node, ConversionContext context,
        ITypeSymbol? through = null) =>
        symbol.ContainingType is { } declaring && declaring.Locations.Any(location => location.IsInSource)
        && symbol.ReportIfReadOffAKeptOutValue(declaring, WhereWritten(node, context), context, through);

    private static bool ReportIfReadOffAKeptOutValue(this ISymbol symbol, INamedTypeSymbol declaring, SyntaxNode node,
        ConversionContext context, ITypeSymbol? through)
    {
        if (symbol.IsStatic || symbol.ExtensionBlockHome() is not null || !declaring.IsKeptOut()) return false;
        INamedTypeSymbol? overOneThatStays = null;
        if (Crosses(through))
        {
            if (declaring.TypeKind == TypeKind.Class && !WireMember.IsWritten(symbol)) overOneThatStays = OverOneThatStays(through);
            if (overOneThatStays is null) return false;
        }
        if (IsTold(node, context)) return false;
        if (overOneThatStays is not null) context.RefusedTwins.Add(overOneThatStays.TwinReference());
        return Refuse(node, "EQ2010", KeptOutMessage($"{declaring.ToDisplayString()}.{symbol.Name}"), context);
    }

    /// <summary>
    /// Reports and returns true when no twin holds <paramref name="symbol"/>, an instance member C# reaches on a value of
    /// <paramref name="over"/> with no name of it in the code: one a type that crosses takes from an interface that stays on the
    /// server (#3190), or one of a value whose own type stays there (#3026). A site says it once.
    /// </summary>
    internal static bool ReportIfNoTwinHolds(this ISymbol symbol, SyntaxNode node, ConversionContext context, ITypeSymbol? over) =>
        symbol.ReportIfFulfilledOnTheServer(node, context, over) || symbol.ReportIfReadOffAKeptOutValue(node, context, over);

    /// <summary>Whether what <paramref name="node"/> reads is refused already: the node itself, the member a call names, or
    /// anything of the receiver.</summary>
    private static bool IsTold(SyntaxNode node, ConversionContext context) =>
        context.Refused.Contains(node) || node is InvocationExpressionSyntax call && context.Refused.Contains(call.Expression)
        || context.RefusedWithin(ReceiverOf(node) ?? node);

    /// <summary>Whether a value of <paramref name="type"/> is one the build writes a module for: a type of the source that does
    /// not stay on the server, and a type parameter that such a type, and none that stays, constrains.</summary>
    private static bool Crosses(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol named => named.Locations.Any(location => location.IsInSource) && !named.IsKeptOut(),
        ITypeParameterSymbol { ConstraintTypes: var constraints } => constraints.Any(Crosses)
            && !constraints.OfType<INamedTypeSymbol>().Any(constraint => constraint.IsKeptOut()),
        _ => false,
    };

    /// <summary>The type a value of <paramref name="type"/> crosses as where that type derives from a class that stays, which
    /// no module can (<see cref="TwinBase.RefusalOf"/>): the type itself, or the one that constrains a type parameter.</summary>
    private static INamedTypeSymbol? OverOneThatStays(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol named => TwinBase.RefusalOf(named) is null ? null : named,
        ITypeParameterSymbol { ConstraintTypes: var constraints } => constraints.Select(OverOneThatStays).FirstOrDefault(over => over is not null),
        _ => null,
    };

    /// <summary>The expression a member is read off: the left of a <c>.</c>, and for a <c>?.</c> binding
    /// the receiver of the conditional access whose tail holds it. Null for a bare member.</summary>
    private static SyntaxNode? ReceiverOf(SyntaxNode node)
    {
        var member = node is InvocationExpressionSyntax invocation ? invocation.Expression : node;
        return member switch
        {
            MemberAccessExpressionSyntax access => access.Expression,
            ElementAccessExpressionSyntax entry => entry.Expression,
            MemberBindingExpressionSyntax or ElementBindingExpressionSyntax => member.Ancestors().OfType<ConditionalAccessExpressionSyntax>()
                .FirstOrDefault(conditional => conditional.WhenNotNull.Span.Contains(member.Span))?.Expression,
            _ => null,
        };
    }

    /// <summary>
    /// Reports and returns true when a subscription, <c>+=</c> or <c>-=</c>, calls an event's accessor that
    /// stays on the server (#1445): marked <c>[ServerOnly]</c>, as <see cref="Parser.ComponentParser.StaysOnTheServer"/>
    /// says for the twins that leave it out. C# calls the accessor for the code without naming it, as it calls
    /// <c>Dispose</c> in a <c>using</c>, and the subscription would call a method the browser does not have. A
    /// subscription bound to an interface's event, or to one that can be overridden, may reach such an accessor
    /// of a type its receiver can be, as a call through a contract may reach a <c>[ServerOnly]</c> method, and is
    /// refused the same way (<see cref="ServerOnlyContracts"/>, #1512): the bound accessor carries no mark.
    /// </summary>
    internal static bool ReportIfAccessorStaysOnTheServer(this IMethodSymbol accessor, SyntaxNode node, ConversionContext context)
    {
        if (accessor.AssociatedSymbol is not IEventSymbol handled) return false;
        var written = WhereWritten(node, context);
        if (accessor.OriginalDefinition.ReadDeclarations().Select(reference => reference.GetSyntax())
                .Any(declaration => Parser.ComponentParser.StaysOnTheServer(declaration, inAComponent: false, context.SemanticModel)))
        {
            var verb = accessor.MethodKind == MethodKind.EventAdd ? "add" : "remove";
            return Refuse(written, "EQ2010",
                $"'{accessor.ContainingType.ToDisplayString()}.{handled.Name}' is subscribed from client code, and its '{verb}' accessor "
                + "stays on the server ([ServerOnly]), which no module holds: the subscription would call a member the browser "
                + "does not have. Subscribe from server code, a [ServerAction] or a [ServerOnly] member, or take the mark off "
                + "the accessor so it crosses.", context);
        }
        // Through a contract: the receiver the subscription is made on, and none through `base`, which runs the
        // base's own accessor.
        var left = (written as AssignmentExpressionSyntax)?.Left;
        if (left is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }) return false;
        var through = left is null ? null
            : ReceiverOf(left) is { } receiver
                ? context.SemanticModel is { } model && model.SyntaxTree == receiver.SyntaxTree ? model.GetTypeInfo(receiver).Type : null
                : TypeOfThis(left, context);
        return accessor.ReportIfFulfilledOnTheServer(written, context, through);
    }

    /// <summary>Tells a refusal at <paramref name="node"/>, an in-tree node, and remembers where it was
    /// told (<see cref="ConversionContext.Refused"/>).</summary>
    private static bool Refuse(SyntaxNode node, string code, string message, ConversionContext context)
    {
        context.Report(node, ConversionSeverity.Error, code, message);
        context.Refused.Add(node);
        return true;
    }

    /// <summary>Whether the call, or the method group, is made on <c>base</c>.</summary>
    private static bool CallsTheBase(SyntaxNode node) => node switch
    {
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } } => true,
        MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } => true,
        _ => false,
    };

    /// <summary>The type a bare call, or a bare method group, is made on: the one its code is declared
    /// in, which <c>this</c> is. Null for any other node, and where the model does not hold its file.</summary>
    private static ITypeSymbol? TypeOfThis(SyntaxNode node, ConversionContext context)
    {
        if (node is not (InvocationExpressionSyntax { Expression: SimpleNameSyntax } or SimpleNameSyntax)) return null;
        var declaration = context.SemanticHelper.Original(node).Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
        return declaration is not null && context.SemanticModel is { } model && model.SyntaxTree == declaration.SyntaxTree
            ? model.GetDeclaredSymbol(declaration) as ITypeSymbol
            : null;
    }

    /// <summary>What EQ2010 says of a call through a contract a member that stays on the server fulfils: the
    /// member, and why a call through the contract cannot reach it.</summary>
    private static string FulfilledOnTheServerMessage(string contract, string open, IReadOnlyList<ServerOnlyContracts.Reached> members)
    {
        var named = string.Join(" and ", members.Select(member => $"'{member.Name}'"));
        if (members.Any(member => member.WithItsType))
            return (members.All(member => member.Name == open) ? $"'{contract}' is" : $"'{contract}' may reach {named},")
                + " declared in a type that stays on the server, and no module holds it, the one of a type that takes it included: "
                + "client code would reach a member the browser does not have. Use it from server code, a [ServerAction] or a "
                + "[ServerOnly] member, or declare it in the type that crosses.";
        return $"'{contract}' may reach {named}, marked [ServerOnly], which no module holds: a call through "
            + "the contract would reach a member the browser does not have. Call it from server code, a "
            + $"[ServerAction] or a [ServerOnly] member, or take [ServerOnly] off {named} so it crosses.";
    }

    /// <summary>
    /// The TYPE named on its own — a construction or a type test, where there is no member to ask about.
    /// Same rule, same message, through the same function: the branch that reported it inline for one
    /// release is how two pieces come to answer the same question each in its own words. A type
    /// declared inside a host-only one is host-only with it. A type of source is the kept-out rule's,
    /// which both sites ask first (<see cref="ReportIfKeptOut"/>).
    /// </summary>
    internal static bool ReportIfHostOnlyType(this ITypeSymbol? type, SyntaxNode node, ConversionContext context)
    {
        if (type is not INamedTypeSymbol named) return false;
        node = WhereWritten(node, context);
        if (named.ReportIfServerPlatform(node, context)) return true;
        if (named.Locations.Any(location => location.IsInSource)) return false;
        for (var at = named; at is not null; at = at.ContainingType)
            if (at.IsHostOnly()) return Report(named, node, context);
        return false;
    }

    private static bool Report(INamedTypeSymbol declaring, SyntaxNode node, ConversionContext context) =>
        Report(declaring, member: null, node, context);

    /// <summary>
    /// A type of source the build writes no twin for, named from client code: it, or a class it
    /// derives from, is marked <c>[ServerOnly]</c> or is an attribute, or it is declared inside a type
    /// that is (<see cref="Services.PlainClassModule.NeverCrosses"/>). The reference named a twin
    /// nothing wrote, <c>Vault$Key</c> for a nested one (#584) and <c>Vault</c> for the app's own
    /// top-level class (#823), which the page met at load.
    /// <para>
    /// Whichever compilation declares it: a type of a project the app references is in source too
    /// (#624), and the type-level fence that refused it while it was read from its assembly said
    /// nothing once it had a source.
    /// </para>
    /// <para>
    /// A component crosses whatever it is marked, where it is declared at the top of its file: the
    /// parser writes a module for every one of those, as <c>[ServerOnly]</c>'s own doc says, so a
    /// page that places it names a twin that exists.
    /// </para>
    /// <para>
    /// A class over one the browser has nothing of is refused here too, a package's with EQ2004: its module could not load
    /// (<see cref="TwinBase.RefusalOf"/>, #2958). One's own module may name it, or another like it: whatever loads that
    /// module names a class that is refused already. What the site knows to do about it, <paramref name="remedy"/>, is said
    /// after the reason.
    /// </para>
    /// </summary>
    internal static bool ReportIfKeptOut(this INamedTypeSymbol type, SyntaxNode node, ConversionContext context, string remedy = "")
    {
        if (!type.Locations.Any(location => location.IsInSource)) return false;
        if (type.IsKeptOut()) Refuse(WhereWritten(node, context), "EQ2010", KeptOutMessage(type.ToDisplayString()) + remedy, context);
        else if (TwinBase.RefusalOf(type) is var (code, message) && !IsInOneNothingLoads(node, context))
            Refuse(WhereWritten(node, context), code, message + remedy, context);
        else return false;
        context.RefusedTwins.Add(type.TwinReference());
        return true;
    }

    /// <summary>Whether <paramref name="node"/> is written in a class <see cref="TwinBase.RefusalOf"/> refuses, whose module nothing may load: the type
    /// that declares it, and not one around that, since a nested type is a module of its own.</summary>
    private static bool IsInOneNothingLoads(SyntaxNode node, ConversionContext context)
    {
        var declaration = context.SemanticHelper.Original(node).AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault();
        return declaration is not null && context.SemanticModel is { } model && model.SyntaxTree == declaration.SyntaxTree
            && model.GetDeclaredSymbol(declaration) is INamedTypeSymbol declaring && TwinBase.RefusalOf(declaring) is not null;
    }

    /// <summary>
    /// Whether the build writes no module for <paramref name="type"/>, a type of source: it, or a class
    /// it derives from, is marked <c>[ServerOnly]</c> or is an attribute, or it is declared inside a type
    /// that is (<see cref="Services.PlainClassModule.NeverCrosses"/>). A component declared at the top of
    /// its file crosses whatever it is marked, except one no module could be written for
    /// (<see cref="TwinBase.KeepsOnTheServer"/>). The rule a fence asks where client code names the type,
    /// and the one that says which types' <c>[ServerOnly]</c> methods a call can reach
    /// (<see cref="ServerOnlyContracts"/>).
    /// </summary>
    internal static bool IsKeptOut(this INamedTypeSymbol type) =>
        !(type.ContainingType is null && type.IsUiComponent() && !TwinBase.KeepsOnTheServer(type)) && Services.PlainClassModule.NeverCrosses(type);

    /// <summary>What EQ2010 says of a type of source the build writes no twin for (#584, #823): where
    /// a fence names it, and where a module's import net does.</summary>
    internal static string KeptOutMessage(string named) =>
        $"'{named}' never reaches the browser: it, or a type it is declared in, is [ServerOnly] "
        + "or an attribute, which the build writes no module for. "
        + "Use it from server code — a [ServerAction], a [ServerOnly] method or class — never from a component's Build.";

    private static bool Report(
        INamedTypeSymbol declaring, string? member, SyntaxNode node, ConversionContext context)
    {
        var named = member is null
            ? declaring.ToDisplayString()
            : $"{declaring.ToDisplayString()}.{member}";

        // Its OWN code, not EQ2004. The two look alike — neither symbol has a translation — and
        // they are not the same error: EQ2004 is an OMISSION, fixed by adding a strategy, while
        // this is a DECISION, and a reader who follows EQ2004's remedy here writes code nobody
        // wants. One code meaning two unrelated things is how EQ2101 went wrong, and the
        // diagnostics baseline asked the question directly when this gained a reporting site.
        return Refuse(node, "EQ2010", Message(named), context);
    }

    /// <summary>
    /// The one wording. A THIRD caller reports this — the emitter, for a host-only type named in a
    /// SIGNATURE rather than in an expression — and it has no ConversionContext to go through, so
    /// the message is what the three share rather than the function. The alternative was a second
    /// text, which is how two pieces come to answer one question each in its own words.
    /// </summary>
    internal static string Message(string named) =>
        $"'{named}' is HOST ONLY ([ServerOnly]) and the "
        + "runtime ships no twin for it, so a client component naming it would fail at hydration "
        + "rather than here. Call it from server code — a [ServerAction], a [ServerOnly] method or class, "
        + "or the realizer — never from a component's Build.";
}
