using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// The call of a member C# finds by its name and calls where the code writes none: the <c>Add</c> of an element
/// (<see cref="AddedElement"/>) and the <c>GetAwaiter</c> of what is awaited (<see cref="AwaiterOfAType"/>). It is lowered as the
/// same call written out is: an extension's, of either kind, through its home with the receiver first, and any other through the
/// name the method holds on its type's twin. One that stays on the server is refused by what asks every call the code does not name
/// (<see cref="UnnamedCalls"/>).
/// </summary>
internal static class ImpliedCall
{
    /// <summary>
    /// <paramref name="method"/> called on <paramref name="receiver"/>, or null where the browser has no form of it: a type of
    /// .NET's that no twin answers for.
    /// </summary>
    /// <param name="receiver">What it is called on.</param>
    /// <param name="type">Its type.</param>
    /// <param name="method">The method, an extension's in either form.</param>
    /// <param name="taken">What the method is handed, an extension's given in the form its receiver is no parameter of.</param>
    /// <param name="at">Where a refusal is reported.</param>
    /// <param name="context">The conversion.</param>
    public static JsExpr? Of(JsExpr receiver, ITypeSymbol? type, IMethodSymbol method, Func<IMethodSymbol, IReadOnlyList<JsExpr>> taken,
        SyntaxNode at, ConversionContext context)
    {
        if (IsAnExtensions(method))
        {
            // The bound tree names a classic extension in its static form: the call's lowering takes the reduced one, on
            // the type it is called on.
            var extension = method is { IsExtensionMethod: true, ReducedFrom: null }
                ? type is null ? null : method.ReduceExtensionMethod(type)
                : method;
            return extension is null ? null : InvocationStrategy.Extension(extension, extension.Name,
                VariableReference.Given(VariableReference.ReceiverOf(extension), receiver), taken(extension), at, context);
        }
        return TwinCarries(method.ContainingType)
            ? JsExpr.Call(JsExpr.Member(receiver, TwinMethodName.Of(method)), taken(method))
            : null;
    }

    /// <summary>
    /// The names the twin of a type holds the members the runtime asks it for under, as the runtime is told them: none where each is
    /// the one C# gives it, and up to the last that is another, a method that hides a base's or stands beside an explicit
    /// implementation of its name (<see cref="TwinMethodName"/>).
    /// </summary>
    /// <param name="members">The members C# binds, null for one it does not ask for, which the runtime is told as a null.</param>
    /// <param name="names">The name each has where nothing else holds it, which the runtime asks for unless it is told another, or null
    /// for one the runtime does not ask for unless it is told to.</param>
    public static IEnumerable<JsExpr> Told(IReadOnlyList<ISymbol?> members, IReadOnlyList<string?> names)
    {
        var held = members.Select(member => member switch
        {
            IMethodSymbol method => TwinMethodName.Of(method),
            { } property => property.MemberTwinName(),
            null => null,
        }).ToArray();
        var told = held.Zip(names).ToList().FindLastIndex(pair => pair.First != pair.Second);
        return held.Take(told + 1).Select(name => JsExpr.Literal(name is null ? "null" : $"'{name}'"));
    }

    /// <summary>Whether <paramref name="method"/> is an extension, a classic one or a C# 14 block's.</summary>
    public static bool IsAnExtensions(IMethodSymbol method) => method.IsExtensionMethod || method.ExtensionBlockHome() is not null;

    /// <summary>Whether the twin of <paramref name="type"/> carries the type's own methods: one eqc
    /// writes (declared in the source, or in a namespace it transpiles whole), or a vocabulary node's.</summary>
    public static bool TwinCarries(INamedTypeSymbol type) =>
        type.Locations.Any(location => location.IsInSource)
        || type.IsTranspiledRuntime()
        || type.IsVocabulary();
}
