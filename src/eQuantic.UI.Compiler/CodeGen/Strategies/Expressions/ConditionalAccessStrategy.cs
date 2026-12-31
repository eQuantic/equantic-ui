using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Null-conditional access — <c>a?.B</c>, <c>a?.M(x)</c>, <c>a?[i]</c>, and every chain hanging
/// off one. ONE mechanism for all of them: the tail is rebuilt with its root binding replaced by
/// an ordinary access on a receiver placeholder, a temporary of its own (<c>?.M(x)</c> →
/// <c>$n0.M(x)</c>), which every other strategy already understands, and the rebuilt nodes are
/// mapped to their in-tree originals so the model keeps answering for them — symbols, receiver
/// type, lambda parameters in the arguments. Then the receiver goes back in front:
/// <c>$n0.filter(p)</c> becomes <c>a?.filter(p)</c>. A translation that does not START with the
/// placeholder (a helper call, a spread) tests the receiver it assigns to the temporary,
/// <c>(($n0 = a) == null ? null : $eq.collections.contains($n0, x))</c>, and the statement it
/// stands in declares the temporary (#539).
/// <para>
/// Before this, the guarded shape was its own dialect: <c>?.M(x)</c> went to a camelCase rename
/// because the real strategies only recognised <c>a.M(x)</c> — so <c>text?.ToUpper()</c> shipped
/// as <c>?.toUpper()</c>, <c>items?.Where(p)</c> as <c>?.where(p)</c>, <c>list?.Count</c> as
/// <c>?.count</c>, and a chain behind a guard could even emit <c>a?.this.trim()</c>. No diagnostic
/// for any of it. The rewrite makes the guarded and plain shapes the SAME translation by
/// construction.
/// </para>
/// </summary>
public class ConditionalAccessStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is ConditionalAccessExpressionSyntax;
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var conditionalAccess = (ConditionalAccessExpressionSyntax)node;
        if (conditionalAccess.IsOmitted(context)) return "undefined";

        // C# 14 null-conditional ASSIGNMENT parses as a conditional access whose WhenNotNull is
        // the assignment itself (`a?.B = v` → ?.(a, ASSIGN(.B, v))) — and JS rejects `?.` on an
        // assignment target outright, so this shape gets its own guarded lowering.
        if (CarriesAssignment(conditionalAccess))
            return NullConditionalAssignment.Convert(conditionalAccess, context)
                ?? context.Unhandled(node, "null-conditional assignment");

        var whenNotNull = conditionalAccess.WhenNotNull;
        var rootBinding = RootBinding(whenNotNull);
        if (rootBinding is null)
            return context.Unhandled(node, "null-conditional access");

        // The guarded member is as bindable as an unguarded one: unbound under an authoritative
        // model is missing references or code that doesn't compile, and the rewritten copy below
        // would otherwise translate by name. Same rule, same code, as the invocation fallback.
        if (rootBinding is MemberBindingExpressionSyntax binding
            && context.SemanticHelper.GetSymbol(binding) is null
            && !context.CanGuess(binding))
        {
            context.Report(node, ConversionSeverity.Error, "EQ2006",
                $"'{binding.Name.Identifier.ValueText}' does not bind in the compiler's semantic model, so any "
                + "translation would be a guess. Either this code does not compile, or the compiler "
                + "is missing references/generated sources — the SDK passes them via --refs/--generated; "
                + "a custom host must do the same.");
        }

        var read = context.Converter.ConvertExpression(conditionalAccess.Expression);
        var owned = ValueCopies.OwnReceiver(conditionalAccess, read, context);
        var receiver = owned ?? read;
        var readsAgain = ReadsAgain(conditionalAccess.Expression, context);
        // A temporary of its own, so a `?.` in the tail of this one binds another.
        var placeholder = readsAgain ? read : context.Temporaries.Fresh();
        var (rebuilt, guarded) = Rebuild(whenNotNull, rootBinding, conditionalAccess.Expression,
            readsAgain ? null : placeholder,
            owned is null ? Received(conditionalAccess, context) : null, context);
        var converted = context.Held.Over(guarded, () => context.Converter.ConvertExpression(rebuilt));

        // `$n0.filter(p)` → `a?.filter(p)`; `$n0[0]` → `a?.[0]`; `$n0(x)` (a delegate's Invoke) →
        // `a?.(x)`. Anything not rooted at the receiver — `$eq.collections.contains($n0, x)`,
        // `[...$n0, x]` — is guarded so the receiver is still evaluated once and null still answers null.
        if (converted.StartsWith(placeholder + ".", StringComparison.Ordinal))
            return AnswersNull(conditionalAccess, $"{receiver}?.{converted[(placeholder.Length + 1)..]}", context);
        if (converted.StartsWith(placeholder + "[", StringComparison.Ordinal)
            || converted.StartsWith(placeholder + "(", StringComparison.Ordinal))
            return AnswersNull(conditionalAccess, $"{receiver}?.{converted[placeholder.Length..]}", context);
        // A tail that is a chain of its own was left bare for this access to settle, and a guard
        // hands it out as it is: `(h == null ? null : Ext.pick(h.name)?.length)` answered undefined
        // where Pick answered null. So the guard settles it, where its value is used.
        if (whenNotNull is ConditionalAccessExpressionSyntax)
            converted = AnswersNull(conditionalAccess, converted, context);
        // No function around the tail: it runs in the function it is written in, so an argument that
        // awaits is awaited there, only when the receiver is not null, and nothing the call answers
        // is awaited (an arrow made async did both, and a task the call returned came back as its
        // result, #536). A receiver read again is tested where it is; any other is assigned to the
        // temporary the statement around it declares (#539).
        if (readsAgain)
            return $"({receiver} == null ? null : {converted})";
        if (context.Temporaries.CanBind)
        {
            context.Temporaries.Bind(placeholder);
            return $"(({placeholder} = {receiver}) == null ? null : {converted})";
        }
        // Nothing is open to declare one: an initializer, which runs outside any statement. C# lets
        // no initializer await, so the arrow that binds the receiver there runs once and never
        // suspends; a tail that awaits anywhere else would have a statement around it.
        if (AwaitsInItsOwnBody(whenNotNull))
            return context.Unhandled(node,
                "null-conditional access (an argument that awaits, where no statement can declare the receiver's temporary)");
        return $"(({placeholder}) => {placeholder} == null ? null : {converted})({receiver})";
    }

    /// <summary>
    /// JavaScript's optional chain answers <c>undefined</c> where C# answers <c>null</c>, and the two
    /// part ways where the value is used: a parameter typed <c>T | null</c> refuses it, JSON drops the
    /// key that holds it, and <c>=== null</c> is false for it (#633). So the chain answers null, except
    /// where nothing can tell: a call that returns nothing (<c>onChanged?.Invoke(x)</c>, whose value C#
    /// never lets anyone use), a statement that discards its value, the left of a <c>??</c>, and the
    /// tail of another chain, which that chain settles, whether it ends as a chain or behind a guard.
    /// </summary>
    private static string AnswersNull(ConditionalAccessExpressionSyntax access, string chain, ConversionContext context)
    {
        if (context.SemanticHelper.GetType(access) is { SpecialType: SpecialType.System_Void }) return chain;
        SyntaxNode node = access;
        while (node.Parent is ParenthesizedExpressionSyntax parenthesized) node = parenthesized;
        var settled = node.Parent switch
        {
            null => true,
            ExpressionStatementSyntax => true,
            ConditionalAccessExpressionSyntax => true,
            BinaryExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceExpression) && coalesce.Left == node => true,
            _ => false,
        };
        return settled ? chain : $"({chain} ?? null)";
    }

    /// <summary>A receiver whose second read nobody can observe, and that nothing between the null
    /// test and the read can change: a local, a parameter, or <c>this</c>.</summary>
    private static bool ReadsAgain(ExpressionSyntax receiver, ConversionContext context) =>
        receiver is ThisExpressionSyntax
        || receiver is IdentifierNameSyntax
            && context.SemanticHelper.GetSymbol(receiver) is ILocalSymbol or IParameterSymbol;

    /// <summary>Whether the tail awaits in the function it is written in: an <c>await</c> inside a
    /// lambda of its own belongs to that lambda, which is async on its own account.</summary>
    private static bool AwaitsInItsOwnBody(ExpressionSyntax tail) =>
        tail.DescendantNodesAndSelf(node => node is not AnonymousFunctionExpressionSyntax)
            .OfType<AwaitExpressionSyntax>()
            .Any();

    /// <summary>The leftmost binding of the tail — the `.B` of `?.B.C(x)`, the `[i]` of `?[i]` —
    /// which is where the receiver is implicitly attached. Null for a tail this does not model.</summary>
    internal static ExpressionSyntax? RootBinding(ExpressionSyntax tail)
    {
        for (ExpressionSyntax current = tail; ;)
        {
            switch (current)
            {
                case MemberBindingExpressionSyntax or ElementBindingExpressionSyntax:
                    return current;
                case InvocationExpressionSyntax invocation:
                    current = invocation.Expression;
                    continue;
                case MemberAccessExpressionSyntax access:
                    current = access.Expression;
                    continue;
                case ElementAccessExpressionSyntax element:
                    current = element.Expression;
                    continue;
                case ConditionalAccessExpressionSyntax nested:
                    current = nested.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } trusted:
                    current = trusted.Operand;
                    continue;
                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// The tail with its root binding replaced by an access on the receiver's placeholder (the temporary
    /// <paramref name="placeholderName"/> names), every rebuilt node mapped to its original (Roslyn's TrackNodes survives the ReplaceNode, so the mapping is exact), and the
    /// placeholder carrying the receiver's TYPE so shape-dependent translations (`.Count` on a Set, `Contains` on an open
    /// collection) still see what they need. A receiver that is read again, where no name is given, takes the placeholder's
    /// place itself, mapped to the receiver it copies. What C# does to the receiver inside the tail (<see cref="Received"/>) is done there, as the
    /// unguarded call's is. The nodes the C# has from the binding up to the tail are answered too, each with what it is over
    /// the placeholder, since what asks for the storage a value is in asks by those (<see cref="HeldNodes.Guarded"/>).
    /// </summary>
    internal static (ExpressionSyntax Rebuilt, IReadOnlyList<KeyValuePair<SyntaxNode, ExpressionSyntax>> Guarded) Rebuild(
        ExpressionSyntax tail, ExpressionSyntax rootBinding, ExpressionSyntax receiverSyntax, string? placeholderName,
        IOperation? received, ConversionContext context)
    {
        var originals = tail.DescendantNodesAndSelf().ToArray();
        var tracked = tail.TrackNodes(originals);
        var trackedRoot = tracked.GetCurrentNode(rootBinding)!;

        // Found again by annotation: the receiver's own name may also be written in the tail.
        var marker = new SyntaxAnnotation();
        ExpressionSyntax placeholder = (placeholderName is null
            ? receiverSyntax.WithoutTrivia()
            : SyntaxFactory.IdentifierName(placeholderName)).WithAdditionalAnnotations(marker);
        SyntaxNode replacement = trackedRoot switch
        {
            MemberBindingExpressionSyntax member => SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression, placeholder, member.Name),
            ElementBindingExpressionSyntax element => SyntaxFactory.ElementAccessExpression(
                placeholder, element.ArgumentList),
            _ => throw new InvalidOperationException("root binding shape"),
        };
        var rebuilt = tracked.ReplaceNode(trackedRoot, replacement);

        foreach (var original in originals)
        {
            if (rebuilt.GetCurrentNode(original) is { } current)
                context.SemanticHelper.MapSynthetic(current, original);
        }

        // The replacement itself is untracked: find it through its annotation and map it to the
        // binding it replaced, so `GetSymbol(memberAccess)` answers the member's symbol.
        var placed = rebuilt.GetAnnotatedNodes(marker).First();
        var access = (ExpressionSyntax)placed.Parent!;
        context.SemanticHelper.MapSynthetic(access, rootBinding);
        if (placeholderName is null) context.SemanticHelper.MapSynthetic(placed, receiverSyntax);
        else context.SemanticHelper.MapType(placed, context.SemanticHelper.GetType(receiverSyntax));
        if (received is not null) context.SemanticHelper.MapOperation(placed, received);

        List<KeyValuePair<SyntaxNode, ExpressionSyntax>> guarded = [new(context.SemanticHelper.Original(rootBinding), access)];
        for (SyntaxNode node = rootBinding; !ReferenceEquals(node, tail);)
        {
            node = node.Parent!;
            if (rebuilt.GetCurrentNode(node) is ExpressionSyntax over) guarded.Add(new(context.SemanticHelper.Original(node), over));
        }
        return (rebuilt, guarded);
    }

    /// <summary>
    /// The receiver as the bound tree hands it to the tail, where C# does something to it there. An extension's receiver is
    /// its first argument, converted as any argument is: <c>tone?.IsTone()</c> over <c>IsTone(this Enum value)</c> boxes the
    /// member. The conversion stands around no syntax, since the tail names its receiver nowhere, so the extension was
    /// handed the member's key and found it no <c>Tone</c> (#2499). And the value inside a nullable is copied out of it, so a
    /// method that writes its value, <c>maybe?.Move(4)</c>, runs on that copy (#2857).
    /// </summary>
    internal static IOperation? Received(ConditionalAccessExpressionSyntax access, ConversionContext context) =>
        context.SemanticHelper.Original(access) is ConditionalAccessExpressionSyntax original
        && context.SemanticHelper.GetOperation(original) is IConditionalAccessOperation bound
        && bound.WhenNotNull.DescendantsAndSelf().OfType<IConditionalAccessInstanceOperation>()
            .FirstOrDefault(received => original.Expression.Span.Contains(received.Syntax.Span)) is { } receiver
        && (receiver.Parent is IConversionOperation { IsImplicit: true } || ValueCopies.IsCopied(receiver.Type, context))
            ? receiver
            : null;

    /// <summary>Whether a <c>?.</c> chain ultimately carries an assignment (`a?.b = v`, `a?.b?.c = v`).</summary>
    private static bool CarriesAssignment(ConditionalAccessExpressionSyntax tail) =>
        tail.WhenNotNull switch
        {
            AssignmentExpressionSyntax => true,
            ConditionalAccessExpressionSyntax deeper => CarriesAssignment(deeper),
            _ => false,
        };

    public int Priority => 15; // Higher priority to intercept before MemberAccessStrategy
}
