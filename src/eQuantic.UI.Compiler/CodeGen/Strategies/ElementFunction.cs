using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The function of one element a lowering hands a walk of the runtime's, a query's or an array's own: written where the
/// C# has no lambda to write it from, as an <c>OfType</c>'s test and a spread's conversion have none.
/// </summary>
internal static class ElementFunction
{
    /// <summary>The element, under a name no C# holds.</summary>
    internal const string Name = "$x";

    /// <summary>The element as an expression, which the body is made from.</summary>
    internal static JsExpr Element { get; } = JsExpr.Identifier(Name);

    /// <summary>The function that answers <paramref name="body"/> for an element.</summary>
    internal static JsExpr Of(JsExpr body, ConversionContext context) =>
        JsExpr.Arrow(context.TypeAnnotations ? $"{Name}: any" : Name, body);
}
