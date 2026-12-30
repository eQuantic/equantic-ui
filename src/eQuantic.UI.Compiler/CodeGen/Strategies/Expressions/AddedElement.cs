using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// One element added to a collection through the <c>Add</c> C# calls for it, which no code names: an element of a collection
/// initializer, over what was constructed (<c>new Bag { 1, 2 }</c>) or over what a member holds (<c>Items = { 1, 2 }</c>), and one of a
/// collection expression (<see cref="CollectionOfAType"/>). ONE lowering, the one every call to that <c>Add</c> has:
/// an EXTENSION's through its home's static, with the collection first (<see cref="ImpliedCall"/>), a
/// dictionary's pair, a set's value, a list's and a collection interface's as <c>Items.Add(1)</c> lowers
/// (<see cref="Primitives.ListMethodStrategy"/>), and the <c>Add</c> of a type whose twin eqc writes, or of a vocabulary node,
/// through the method itself, with what C# hands for the parameters the element leaves out (<see cref="BoundArguments.Added"/>).
/// Each collection's own lowering applies only to its own <c>Add</c>: an extension <c>Add(this List&lt;string&gt;, int)</c> was
/// written as the list's <c>add</c>, which a list does not have, and a set's or a dictionary's own ran in its place.
/// <para>
/// A construction wrote the call itself, by the name <c>add</c>: an extension's threw, and a caller-info parameter
/// answered its default (#3098, #3286).
/// </para>
/// </summary>
internal static class AddedElement
{
    /// <summary>
    /// <paramref name="element"/> of a collection initializer added to <paramref name="receiver"/>, or null where the browser
    /// has no form of its <c>Add</c>, before any of its parts is converted.
    /// </summary>
    public static JsExpr? Of(JsExpr receiver, ITypeSymbol? targetType, ExpressionSyntax element, ConversionContext context)
    {
        var parts = element is InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ComplexElementInitializerExpression } several
            ? several.Expressions.ToList()
            : [element];
        return Through(receiver, targetType, context.SemanticHelper.CollectionInitializerMethod(element),
            context.SemanticHelper.CollectionInitializerCall(element), parts, part => context.Converter.ConvertIr(part), element, context);
    }

    /// <summary>What <paramref name="parts"/> give the collection, through <paramref name="add"/>.</summary>
    /// <param name="receiver">The collection.</param>
    /// <param name="targetType">Its type, which decides where no model can be asked.</param>
    /// <param name="add">The method C# calls, an extension's in either form.</param>
    /// <param name="bound">The call as the bound tree holds it, or null where there is none.</param>
    /// <param name="parts">What the element writes: its value, or the values of a <c>{ a, b }</c>.</param>
    /// <param name="convert">What each is on this side.</param>
    /// <param name="at">Where a refusal is reported.</param>
    /// <param name="context">The conversion.</param>
    /// <param name="told">The name the bound call gives what it adds where the code writes another, and what the code writes: what
    /// C# hands a parameter that asks for the text of it.</param>
    internal static JsExpr? Through(JsExpr receiver, ITypeSymbol? targetType, IMethodSymbol? add, IInvocationOperation? bound,
        IReadOnlyList<ExpressionSyntax> parts, Func<ExpressionSyntax, JsExpr> convert, SyntaxNode at, ConversionContext context,
        (string Name, string Written)? told = null)
    {
        IReadOnlyList<JsExpr> Taken(IMethodSymbol method) =>
            bound is not null && BoundArguments.Added(bound, method, convert, context, told) is { } taken
                ? taken
                : VariableReference.Given(method, parts.Select(convert));

        if (add is not null && ImpliedCall.IsAnExtensions(add)) return ImpliedCall.Of(receiver, targetType, add, Taken, at, context);

        // A collection of .NET's, or its interface, has a lowering of its own below, which asks nothing of what may stand behind it.
        if (add?.ReportIfHostOnly(at, context, targetType) == true) return JsExpr.Literal("undefined");
        var declaring = add?.ContainingType;
        if (add is null ? targetType.IsDictionary() : declaring.IsDictionary())
            return parts.Count == 2 ? Types.DictionaryStrategy.Add(receiver, convert(parts[0]), convert(parts[1])) : null;

        var owner = declaring?.OriginalDefinition.ToDisplayString() ?? "";
        if (owner is "System.Collections.Generic.HashSet<T>" or "System.Collections.Generic.ISet<T>"
            or "System.Collections.Generic.SortedSet<T>")
            return parts.Count == 1 ? JsExpr.Call(JsExpr.Member(receiver, "add"), convert(parts[0])) : null;
        if (Primitives.ListMethodStrategy.Lowers(add))
            return Primitives.ListMethodStrategy.Add(add, receiver, [.. parts.Select(convert)], context);

        return add is null ? null : ImpliedCall.Of(receiver, targetType, add, Taken, at, context);
    }
}
