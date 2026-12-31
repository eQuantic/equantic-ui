using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The twin of a type that implements <c>IEnumerable&lt;T&gt;</c> is enumerated as the type's own
/// <c>GetEnumerator()</c> says (#612). A <c>foreach</c>, a spread, <c>string.Join</c> and every LINQ
/// operator reach a sequence in the browser through JavaScript's iteration, <c>[Symbol.iterator]</c>,
/// which nothing wrote, so each threw over a class of the app's. And the twin held the type's two
/// <c>GetEnumerator</c>s under one name: the explicit <c>IEnumerable.GetEnumerator()</c> was written
/// after the generic one, over it, and called itself.
/// <para>
/// So the twin of the type that declares the method its iteration goes through, its implementation of
/// <c>IEnumerable&lt;T&gt;.GetEnumerator()</c> (or of the non-generic one, for a type that implements no
/// <c>IEnumerable&lt;T&gt;</c>), carries a <c>[Symbol.iterator]</c> that calls it, by the name it holds
/// (<see cref="TwinMethodName"/>), and walks what it returns (<c>$eq.linq.iterate</c>): an enumerator an
/// iterator method filled, or one the app wrote, by its <c>MoveNext</c> and <c>Current</c>. That is what
/// LINQ, a spread, <c>string.Join</c> and a <c>foreach</c> over the interface reach in .NET. A
/// <c>foreach</c> over the class itself binds the type's own public <c>GetEnumerator()</c> where it has
/// one, which may answer another sequence, and calls it (<see cref="ForEachSource"/>). A derived type
/// inherits the iterator, and its override of the method answers.
/// </para>
/// <para>
/// The two <c>GetEnumerator</c>s are two members. An explicit <c>IEnumerable&lt;T&gt;.GetEnumerator()</c>
/// holds the interface's name and the public one beside it a name of its own
/// (<see cref="TwinMethodName.ExplicitBeside"/>): merged into one, the public one answered for LINQ too,
/// where C# lets the two walk different sequences (Copilot's review of #708). The non-generic member beside
/// the generic interface's is not written: <c>IEnumerable&lt;T&gt;</c> derives from <c>IEnumerable</c>, so
/// by its contract the two answer alike, and written after the generic one it replaced it and called
/// itself. Nor is an explicit <c>Current</c> beside the type's own public one, since the twin holds one
/// property per name: the public one answers for both.
/// </para>
/// <para>
/// C# does not hold a type to that contract, so the build does (<see cref="Services.OverloadedMethods"/>,
/// Copilot's second review of #708). A member the twin holds once with another answers as that one only
/// where it hands back what that one answers (<see cref="AnswersAs"/>), and a type that implements
/// <c>IEnumerable&lt;T&gt;</c>, or <c>IEnumerator&lt;T&gt;</c>, over two types would walk one sequence, or
/// read one <c>Current</c>, for both (<see cref="Over"/>): each is refused, where the twin walked or read
/// the other's answer.
/// </para>
/// </summary>
internal static class IterableTwin
{
    /// <summary>The name of the member JavaScript's iteration reads.</summary>
    private const string Iterator = "[Symbol.iterator]";

    /// <summary>The name of the member JavaScript's <c>for await</c> reads.</summary>
    private const string AsyncIterator = "[Symbol.asyncIterator]";

    /// <summary>
    /// The method <paramref name="type"/>'s iteration goes through: what implements
    /// <c>IEnumerable&lt;T&gt;.GetEnumerator()</c> for it, or the non-generic <c>IEnumerable</c>'s where it
    /// implements no <c>IEnumerable&lt;T&gt;</c>; null for a type that is no sequence. A type that implements
    /// <c>IEnumerable&lt;T&gt;</c> over two types is refused (<see cref="Over"/>).
    /// </summary>
    public static IMethodSymbol? EnumeratorOf(INamedTypeSymbol type)
    {
        var generic = type.AllInterfaces.FirstOrDefault(face =>
            face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
        var plain = type.AllInterfaces.FirstOrDefault(face => face.SpecialType == SpecialType.System_Collections_IEnumerable);
        foreach (var face in new[] { generic, plain })
        {
            if (face?.GetMembers("GetEnumerator").OfType<IMethodSymbol>().FirstOrDefault() is { } contract
                && type.FindImplementationForInterfaceMember(contract) is IMethodSymbol answer)
                return answer;
        }
        return null;
    }

    /// <summary>
    /// The method an <c>await foreach</c> over the interface goes through: what implements
    /// <c>IAsyncEnumerable&lt;T&gt;.GetAsyncEnumerator()</c> for <paramref name="type"/>, or null for a type that is no async sequence.
    /// </summary>
    private static IMethodSymbol? AsyncEnumeratorOf(INamedTypeSymbol type) =>
        Implementation(type, OverAsync(type, "IAsyncEnumerable").FirstOrDefault(), "GetAsyncEnumerator") as IMethodSymbol;

    /// <summary>The constructions of <c>IAsyncEnumerable&lt;T&gt;</c> or <c>IAsyncEnumerator&lt;T&gt;</c> that <paramref name="type"/>
    /// implements, each once, as <see cref="Over"/> answers the ones of a sequence that waits for nothing.</summary>
    public static IReadOnlyList<INamedTypeSymbol> OverAsync(INamedTypeSymbol type, string name) =>
        type.AllInterfaces.Where(face => face is { Arity: 1 } && face.Name == name && face.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic")
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToList();

    /// <summary>
    /// What a <c>foreach</c> or an <c>await foreach</c> walks where the enumerator it binds is a method of the app's other
    /// than the one the collection's own iteration calls: the runtime's walk over that method's enumerator, called as C# binds it.
    /// A <c>foreach</c> over a class with a public <c>GetEnumerator()</c> beside an explicit
    /// <c>IEnumerable&lt;T&gt;.GetEnumerator()</c> walks the public one, and one over a type an extension gives a
    /// <c>GetEnumerator</c> walks what the extension answers (#3373). Null for every other loop, which walks the collection's own
    /// iteration. A walk the browser has no form of is refused (EQ2004): through an extension of a package that carries no source, and
    /// through an enumerator whose <c>MoveNextAsync</c> or <c>DisposeAsync</c> answers no task.
    /// </summary>
    public static JsExpr? ForEachSource(CommonForEachStatementSyntax loop, ITypeSymbol? collection, JsExpr source, ConversionContext context)
    {
        if (context.SemanticHelper.ForEachInfo(loop) is not { GetEnumeratorMethod: { } bound } info) return null;
        if (info.IsAsynchronous && new[] { info.MoveNextMethod, info.DisposeMethod }.FirstOrDefault(step =>
                step is not null && !Strategies.Expressions.AwaiterOfAType.IsAPromise(step.ReturnType)) is { } unknown)
            return Refused(loop, unknown, "Answer a ValueTask or a Task from it.", context);
        JsExpr? enumerator;
        if (Strategies.Expressions.ImpliedCall.IsAnExtensions(bound))
        {
            if (!Strategies.Expressions.ImpliedCall.TwinCarries(bound.ExtensionBlockHome() ?? bound.ContainingType))
                return Refused(loop, bound, "Bring the source that declares it into the compilation, or walk a sequence the type hands out.", context);
            enumerator = Strategies.Expressions.ImpliedCall.Of(source, collection, bound, extension => Strategies.BoundArguments.NoneGiven(extension, context), loop.Expression, context);
        }
        else if (bound.IsStatic || !bound.Locations.Any(location => location.IsInSource)
            || collection is INamedTypeSymbol named && (info.IsAsynchronous ? AsyncEnumeratorOf(named) : EnumeratorOf(named)) is { } iterated
               && Same(iterated, bound))
            return null;
        else
            enumerator = JsExpr.Call(JsExpr.Member(source, TwinMethodName.Of(bound)), Strategies.BoundArguments.NoneGiven(bound, context));
        // The loop steps a variable of its own, and the method may answer a cursor something else keeps.
        if (enumerator is not null && Strategies.ValueCopies.IsMutableValue(bound.ReturnType)) enumerator = Strategies.ValueCopies.Copy(bound.ReturnType, enumerator);
        context.UsedHelpers.Add(Eq.Import);
        var disposes = info.IsAsynchronous || info.DisposeMethod is { ContainingType.TypeKind: not TypeKind.Interface } ? info.DisposeMethod : null;
        return JsExpr.Call(JsExpr.Identifier(info.IsAsynchronous ? Eq.LinqIterateAsync : Eq.LinqIterate),
            [enumerator ?? source, .. Strategies.Expressions.ImpliedCall.Told([info.MoveNextMethod, info.CurrentProperty, disposes], info.IsAsynchronous ? AsyncSteps : PlainSteps)]);
    }

    /// <summary>
    /// The names the runtime steps an enumerator by, its next item's method, its item's property and its disposal. A method that
    /// answers an interface's holds the interface's name, or its type is refused (EQ1007), so what C# binds there names it too.
    /// <para>
    /// An <c>await foreach</c> disposes what the type its enumerator is declared as disposes, and nothing where that has no
    /// <c>DisposeAsync</c>. A <c>foreach</c> asks the enumerator itself whether it is an <c>IDisposable</c>, as the runtime does, and
    /// finds a <c>Dispose</c> by its name on a <c>ref struct</c> alone, which is the one name the runtime is told.
    /// </para>
    /// </summary>
    private static readonly string?[] PlainSteps = ["moveNext", "current", null], AsyncSteps = ["moveNextAsync", "current", "disposeAsync"];

    private static JsExpr Refused(CommonForEachStatementSyntax loop, IMethodSymbol method, string instead, ConversionContext context)
    {
        context.Report(loop.Expression, ConversionSeverity.Error, "EQ2004",
            $"The loop calls '{method.ToDisplayString()}', which has no JavaScript translation, so '{loop.Expression}' has nothing to walk in the browser. {instead}");
        return JsExpr.Literal("undefined");
    }

    /// <summary>
    /// Whether the twin leaves <paramref name="member"/> out, an explicit implementation of a member of the
    /// enumeration interfaces: the non-generic <c>IEnumerable</c>'s or <c>IEnumerator</c>'s beside the
    /// generic interface's member of its name, which another member answers, and a <c>Current</c> beside
    /// the type's own public one. Each holds one name on the twin with the member that stays, and answers
    /// alike by the interfaces' contract: written after it, the explicit one replaced it and read itself.
    /// </summary>
    public static bool LeavesOut(ISymbol member)
    {
        var implemented = member switch
        {
            IMethodSymbol method => method.ExplicitInterfaceImplementations.Cast<ISymbol>(),
            IPropertySymbol property => property.ExplicitInterfaceImplementations.Cast<ISymbol>(),
            _ => [],
        };
        foreach (var contract in implemented)
        {
            var generic = contract.ContainingType.OriginalDefinition.SpecialType switch
            {
                SpecialType.System_Collections_IEnumerable => SpecialType.System_Collections_Generic_IEnumerable_T,
                SpecialType.System_Collections_IEnumerator => SpecialType.System_Collections_Generic_IEnumerator_T,
                SpecialType.System_Collections_Generic_IEnumerator_T => SpecialType.System_Collections_Generic_IEnumerator_T,
                _ => SpecialType.None,
            };
            if (generic == SpecialType.None) continue;
            if (member is IPropertySymbol && OwnProperty(member.ContainingType, contract.Name) is { } own
                && !SymbolEqualityComparer.Default.Equals(own.OriginalDefinition, member.OriginalDefinition))
                return true;
            if (contract.ContainingType.OriginalDefinition.SpecialType == generic) continue;
            if (member.ContainingType.AllInterfaces.FirstOrDefault(face => face.OriginalDefinition.SpecialType == generic)
                    ?.GetMembers(contract.Name).FirstOrDefault() is { } counterpart
                // Every type that takes an interface answers the generic one, so an interface's own explicit member has it
                // beside it wherever it goes (#3291).
                && (member.ContainingType.TypeKind == TypeKind.Interface
                    || member.ContainingType.FindImplementationForInterfaceMember(counterpart) is { } answer
                    && !SymbolEqualityComparer.Default.Equals(answer.OriginalDefinition, member.OriginalDefinition)))
                return true;
        }
        return false;
    }

    /// <summary>
    /// The constructions of the generic interface <paramref name="kind"/> (<c>IEnumerable&lt;T&gt;</c> or
    /// <c>IEnumerator&lt;T&gt;</c>) that <paramref name="type"/> implements, each once. The twin has one
    /// iteration, which LINQ, a spread, <c>string.Join</c> and a <c>foreach</c> over each of them walk, and
    /// one <c>current</c>, so a type with two would answer one of them with the other's sequence.
    /// </summary>
    public static IReadOnlyList<INamedTypeSymbol> Over(INamedTypeSymbol type, SpecialType kind) =>
        type.AllInterfaces.Where(face => face.OriginalDefinition.SpecialType == kind)
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToList();

    /// <summary>
    /// The members whose answers <paramref name="type"/>'s twin holds once, each with the one it holds: the
    /// implementation of the non-generic <c>IEnumerable.GetEnumerator()</c> beside the generic one's, which
    /// the twin's iteration calls (<see cref="EnumeratorOf"/>), and each implementation of
    /// <c>IEnumerator.Current</c> and <c>IEnumerator&lt;T&gt;.Current</c> beside the <c>current</c> the twin
    /// holds, the type's own public <c>Current</c> where it has one. Only the pairs of two members.
    /// </summary>
    public static IEnumerable<(ISymbol Member, ISymbol Held)> HeldOnce(INamedTypeSymbol type)
    {
        if (Over(type, SpecialType.System_Collections_Generic_IEnumerable_T) is [var sequence]
            && Implementation(type, sequence, "GetEnumerator") is { } walked
            && Implementation(type, Plain(type, SpecialType.System_Collections_IEnumerable), "GetEnumerator") is { } plain
            && !Same(plain, walked))
            yield return (plain, walked);
        if (Over(type, SpecialType.System_Collections_Generic_IEnumerator_T) is not [var enumerator]) yield break;
        var generic = Implementation(type, enumerator, "Current");
        if ((OwnProperty(type, "Current") ?? generic) is not { } held) yield break;
        foreach (var answer in new[] { generic, Implementation(type, Plain(type, SpecialType.System_Collections_IEnumerator), "Current") })
            if (answer is not null && !Same(answer, held))
                yield return (answer, held);
    }

    /// <summary>
    /// Whether <paramref name="member"/> answers as <paramref name="held"/>, the member the twin holds in
    /// its place (<see cref="HeldOnce"/>): its body hands back what a member of the same object answers
    /// (<see cref="ExplicitImplementations.HandsOff"/>), and that member is the one <paramref name="held"/>
    /// reaches the same way, each followed through every such hand-off
    /// (<c>IEnumerator IEnumerable.GetEnumerator() =&gt; GetEnumerator();</c>,
    /// <c>object IEnumerator.Current =&gt; Current;</c>, a cast to the interface included). Anything else
    /// may answer otherwise, which C# allows: an iterator of its own walked the generic one's sequence in
    /// the browser, and a <c>Current</c> of its own read the public one's. One an interface declares for the types that
    /// take it hands on what the interface's member answers, which is <paramref name="type"/>'s own answer to it, whether the
    /// interface gives that member a body or not (#3291).
    /// </summary>
    public static bool AnswersAs(INamedTypeSymbol type, ISymbol member, ISymbol held, Compilation compilation)
    {
        return ExplicitImplementations.Reached(member, compilation) is { } reached
            && Same(Answered(reached), Answered(ExplicitImplementations.Reached(held, compilation) ?? held));

        // An interface's member is the type's answer to it, whose own hand-offs are followed in turn.
        ISymbol Answered(ISymbol at)
        {
            var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            while (seen.Add(at) && at.ContainingType?.TypeKind == TypeKind.Interface && Own(at) is { } answer)
                at = ExplicitImplementations.Reached(answer, compilation) ?? answer;
            return at;
        }

        // A generic interface's body names its members over its own T, which the type takes over a type of its own.
        ISymbol? Own(ISymbol asked) => type.FindImplementationForInterfaceMember(asked)
            ?? (type.AllInterfaces.Where(face => Same(face, asked.ContainingType)).ToList() is [var taken]
                && taken.GetMembers(asked.Name).FirstOrDefault(member => Same(member, asked)) is { } held
                    ? type.FindImplementationForInterfaceMember(held) : null);
    }

    /// <summary>Whether <paramref name="type"/>'s twin answers <paramref name="contract"/>, the non-generic
    /// <c>IEnumerable.GetEnumerator()</c> or <c>IEnumerator.Current</c>, with what the generic one's answers
    /// (<see cref="HeldOnce"/>), so nothing in the browser asks for it.</summary>
    public static bool AnswersWithTheGenericOne(INamedTypeSymbol type, ISymbol contract) => GenericAnswer(type, contract) is not null;

    /// <summary>The member of <paramref name="type"/> that answers the generic interface's member of the name
    /// <paramref name="contract"/> has on the non-generic one, which is what the browser walks for both, or null.</summary>
    internal static ISymbol? GenericAnswer(INamedTypeSymbol type, ISymbol contract) =>
        contract.ContainingType.SpecialType switch
        {
            SpecialType.System_Collections_IEnumerable => Over(type, SpecialType.System_Collections_Generic_IEnumerable_T),
            SpecialType.System_Collections_IEnumerator => Over(type, SpecialType.System_Collections_Generic_IEnumerator_T),
            _ => [],
        } is [var generic, ..] && generic.GetMembers(contract.Name).FirstOrDefault() is { } asked
            ? type.FindImplementationForInterfaceMember(asked) ?? asked
            : null;

    /// <summary>The member <paramref name="type"/> implements <paramref name="face"/>'s member of
    /// <paramref name="name"/> with, or null.</summary>
    private static ISymbol? Implementation(INamedTypeSymbol type, INamedTypeSymbol? face, string name) =>
        face?.GetMembers(name).FirstOrDefault() is { } contract ? type.FindImplementationForInterfaceMember(contract) : null;

    /// <summary>The non-generic interface of <paramref name="kind"/> that <paramref name="type"/> implements, or null.</summary>
    private static INamedTypeSymbol? Plain(INamedTypeSymbol type, SpecialType kind) =>
        type.AllInterfaces.FirstOrDefault(face => face.SpecialType == kind);

    private static bool Same(ISymbol one, ISymbol other) =>
        SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, other.OriginalDefinition);

    /// <summary>The type's own public instance property of <paramref name="name"/>, declared on it or a
    /// base, or null.</summary>
    private static IPropertySymbol? OwnProperty(INamedTypeSymbol type, string name)
    {
        for (var at = type; at is not null; at = at.BaseType)
            foreach (var property in at.GetMembers(name).OfType<IPropertySymbol>())
                if (property is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public })
                    return property;
        return null;
    }

    /// <summary>
    /// <c>[Symbol.iterator]() { return $eq.linq.iterate(this.getEnumerator()); }</c> for the twin of the type
    /// that declares the method its iteration goes through, or takes it from an interface, whose defaults its twin
    /// carries (#3291), and <c>[Symbol.asyncIterator]</c> the same way for a type an <c>await foreach</c> walks (#3373). None for any
    /// other: a type that is no sequence, one whose <c>GetEnumerator()</c> stays on the server, or one that inherits its iteration
    /// from a base's twin.
    /// </summary>
    public static IEnumerable<JsClassMember> IteratorsOf(INamedTypeSymbol type, CSharpToJsConverter converter)
    {
        foreach (var (name, walk, method) in new (string, string, Func<INamedTypeSymbol, IMethodSymbol?>)[]
                 { (Iterator, Eq.LinqIterate, EnumeratorOf), (AsyncIterator, Eq.LinqIterateAsync, AsyncEnumeratorOf) })
        {
            if (method(type) is not { } through || through.IsHostOnly()
                || !(Same(through.ContainingType, type) || through.ContainingType.TypeKind == TypeKind.Interface
                    // The base iterates through a default both take.
                    && !(type.BaseType is { } parent && method(parent) is { } inherited && Same(inherited, through))))
                continue;
            converter.UsedHelpers.Add(Eq.Import);
            yield return JsClassMember.Method("", name, "", "", "",
                JsStatement.Block([JsStatement.Return(JsExpr.Call(JsExpr.Identifier(walk),
                    // The token the interface's own default is, which the method that answers it need not declare.
                    JsExpr.Call(JsExpr.ThisMember(TwinMethodName.Of(through)), [.. through.Parameters.Select(parameter => JsExpr.Opaque(converter.DefaultOf(parameter.Type)))])))]));
        }
    }

    /// <summary>
    /// Refuses a <c>foreach</c> or <c>await foreach</c> whose bound enumeration protocol reaches a
    /// <c>[ServerOnly]</c> method or type: <c>GetEnumerator</c>/<c>GetAsyncEnumerator</c> (instance,
    /// interface or extension), <c>MoveNext</c>/<c>MoveNextAsync</c>, <c>Current</c> or
    /// <c>Dispose</c>/<c>DisposeAsync</c>. One over a sequence .NET makes, an array's among them, is walked by no enumerator an app can have
    /// written (<see cref="SequenceOfDotNet"/>): asked of the <c>IEnumerator</c> an array is said to answer, a marked cursor anywhere in the
    /// app refused it (#3291).
    /// </summary>
    public static void FenceForEach(CommonForEachStatementSyntax statement, ITypeSymbol? collection,
        ConversionContext context)
    {
        var isDotNets = SequenceOfDotNet.Is(statement.Expression, context);
        if (context.SemanticHelper.ForEachInfo(statement) is not { GetEnumeratorMethod: { } bound } info)
        {
            FenceEnumeration(collection, statement.Expression, context);
            return;
        }
        var before = context.Diagnostics.Count;
        if ((bound.ReducedFrom ?? bound) is { IsExtensionMethod: true } extension)
        {
            extension.ReportIfHostOnly(statement.Expression, context);
            extension.ContainingType.ReportIfKeptOut(statement.Expression, context);
        }
        else if (bound.ExtensionBlockHome() is { } home)
        {
            bound.ReportIfHostOnly(statement.Expression, context);
            home.ReportIfKeptOut(statement.Expression, context);
        }
        else
        {
            if (isDotNets) return;
            bound.ReportIfHostOnly(statement.Expression, context, collection);
        }
        if (context.Diagnostics.Count > before) return;
        var enumerator = bound.ReturnType;
        info.MoveNextMethod?.ReportIfHostOnly(statement.Expression, context, enumerator);
        ((ISymbol?)info.CurrentProperty?.GetMethod ?? info.CurrentProperty)?.ReportIfHostOnly(statement.Expression, context, enumerator);
        info.DisposeMethod?.ReportIfHostOnly(statement.Expression, context, enumerator);
    }

    /// <summary>
    /// Refuses an implicit iteration (a collection expression spread <c>[.. xs]</c> or a LINQ source) over a
    /// sequence whose <c>GetEnumerator()</c> or enumerator protocol (<c>MoveNext</c>, <c>Current</c>,
    /// <c>Dispose</c>) is <c>[ServerOnly]</c>. A sequence .NET makes is walked by .NET's own (<see cref="SequenceOfDotNet"/>), and one
    /// of a type parameter by what the parameter is constrained to.
    /// </summary>
    public static void FenceEnumeration(ITypeSymbol? sequence, SyntaxNode at, ConversionContext context)
    {
        if (at is ExpressionSyntax written && SequenceOfDotNet.Is(written, context)) return;
        var before = context.Diagnostics.Count;
        foreach (var said in sequence.TypesItSays())
        {
            // Whatever is walked is all that the parameter is constrained to, and not one of them alone.
            FenceWalk(said, sequence is ITypeParameterSymbol ? sequence : said, at, context);
            if (context.Diagnostics.Count > before) return;
        }
    }

    private static void FenceWalk(INamedTypeSymbol named, ITypeSymbol through, SyntaxNode at, ConversionContext context)
    {
        var enumerator = named.TypeKind == TypeKind.Interface
            ? named.GetMembers("GetEnumerator").OfType<IMethodSymbol>().FirstOrDefault()
              ?? named.AllInterfaces.SelectMany(face => face.GetMembers("GetEnumerator")).OfType<IMethodSymbol>().FirstOrDefault()
            : EnumeratorOf(named) ?? named.GetMembers("GetEnumerator").OfType<IMethodSymbol>()
                .FirstOrDefault(method => method is { IsStatic: false, Parameters.Length: 0 });
        if (enumerator is null) return;
        var before = context.Diagnostics.Count;
        enumerator.ReportIfHostOnly(at, context, through);
        if (context.Diagnostics.Count > before || enumerator.ReturnType.UnwrapNullable() is not INamedTypeSymbol cursor) return;
        ProtocolMethod(cursor, "MoveNext")?.ReportIfHostOnly(at, context, cursor);
        var current = ProtocolProperty(cursor, "Current");
        ((ISymbol?)current?.GetMethod ?? current)?.ReportIfHostOnly(at, context, cursor);
        ProtocolMethod(cursor, "Dispose")?.ReportIfHostOnly(at, context, cursor);
    }

    private static IMethodSymbol? ProtocolMethod(INamedTypeSymbol type, string name)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (at.GetMembers(name).OfType<IMethodSymbol>()
                    .FirstOrDefault(method => method is { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public })
                is { } own)
                return own;
        foreach (var face in type.AllInterfaces)
            if (face.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(method => method.Parameters.Length == 0) is { } contract)
                return type.TypeKind == TypeKind.Interface
                    ? contract
                    : type.FindImplementationForInterfaceMember(contract) as IMethodSymbol ?? contract;
        return null;
    }

    private static IPropertySymbol? ProtocolProperty(INamedTypeSymbol type, string name)
    {
        if (OwnProperty(type, name) is { } own) return own;
        foreach (var face in type.AllInterfaces)
            if (face.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault() is { } contract)
                return type.TypeKind == TypeKind.Interface
                    ? contract
                    : type.FindImplementationForInterfaceMember(contract) as IPropertySymbol ?? contract;
        return null;
    }
}
