using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A constructor's <c>ref</c> and <c>out</c> parameters. A method hands them back in the object it answers
/// (<see cref="OutParameters"/>), and a constructor has none to answer: what <c>new</c> gives is the object it made. So it is
/// handed a REFERENCE to the caller's variable, as C# hands it one, an object whose one property reads and writes that
/// variable, and its body reads and writes the parameter through it:
/// <code>
/// // C#:  new Reader(text, ref at)            public Reader(string text, ref int at) { at++; }
/// new Reader(text, { get v() { return at; }, set v($v) { at = $v; } });       constructor(text, at) { at.v++; }
/// </code>
/// A constructor that hands the parameter on, to its base's, to another of its type or to one it calls, hands the reference
/// it was given.
/// </summary>
internal static class ConstructorReference
{
    /// <summary>The one property of a reference.</summary>
    private const string Value = "v";

    /// <summary>Whether <paramref name="symbol"/> is a parameter a constructor holds as a reference.</summary>
    public static bool Is(ISymbol? symbol) => symbol is IParameterSymbol
    {
        RefKind: RefKind.Ref or RefKind.Out, ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor }
    };

    /// <summary>What the parameter named <paramref name="parameter"/> stands for: the variable it refers to.</summary>
    public static JsExpr Variable(string parameter) => JsExpr.Member(JsExpr.Identifier(parameter), Value);

    /// <summary>The TypeScript of a reference to a variable of <paramref name="type"/>.</summary>
    public static string Type(string type) => type == "any" ? type : $"{{ {Value}: {type} }}";

    /// <summary>An argument of a <c>new</c>: the reference it hands, or its value.</summary>
    public static JsExpr Argument(ExpressionSyntax argument, ConversionContext context) =>
        To(argument, context) ?? context.Converter.ConvertIr(argument);

    /// <summary>
    /// The reference <paramref name="argument"/> hands a constructor, or null where it hands it a value. What the variable is
    /// reached through (an element's array and index, a member's object) is evaluated here, once, as C# takes the address
    /// before the call. The values the variable is a member of are given their copy when it is written
    /// (<see cref="ValueCopies"/>). An <c>out</c> of a value the constructor may fill a member at a time starts as its zero,
    /// and the caller's variable takes it with the first write.
    /// </summary>
    public static JsExpr? To(ExpressionSyntax argument, ConversionContext context)
    {
        // The bound tree has no parentheses, so what it hands is the expression inside the argument's.
        SyntaxNode written = argument;
        while (written.Parent is ParenthesizedExpressionSyntax around) written = around;
        if (written.Parent is not ArgumentSyntax
            {
                Parent.Parent: BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax
            } handed
            || !handed.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) && !handed.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
            // A `ref readonly` parameter is only read, so it takes the value whichever keyword hands it.
            || context.SemanticHelper.GetArgument(handed)?.Parameter?.RefKind is not (RefKind.Ref or RefKind.Out))
            return null;

        var zero = handed.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
            ? ValueCopies.Unassigned(context.SemanticHelper.GetType(argument), context)
            : null;
        if (OutArgument.IsDiscard(handed, context))
            return JsExpr.Opaque($"{{ {Value}: {(zero is not null ? JsExprWriter.Write(zero) : context.Converter.TypeAnnotations ? "undefined!" : "undefined")} }}");

        var target = argument;
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        if (target is ThisExpressionSyntax)
        {
            context.Report(handed, ConversionSeverity.Error, "EQ2008",
                "'this' handed to a constructor by reference is not lowered: JavaScript has no variable for it. "
                + "Hand the constructor a local, and assign the local to 'this' after.");
            return JsExpr.Identifier("undefined");
        }
        // A parameter that is a reference is handed on as it is.
        if (Is(context.SemanticHelper.GetSymbol(target)) && context.Converter.ConvertIr(target) is JsMember { Target: var reference })
            return reference;

        var names = new List<string>();
        var taken = new List<JsExpr>();
        string Taken(JsExpr part)
        {
            if (part is JsLiteral) return JsExprWriter.Write(part);
            names.Add($"$r{names.Count}");
            taken.Add(part);
            return names[^1];
        }
        var holders = new List<ValueCopies.Holder>();
        var variable = OutArgument.Place(handed, context, Taken, holders);
        var copies = ValueCopies.WritesACopy(target, context)
            ? string.Concat(holders.Select(holder => $"{JsExprWriter.Write(holder.Copied)}; "))
            : "";
        var held = "";
        if (zero is not null)
        {
            held = "$z";
            names.Add(held);
            taken.Add(zero);
        }
        var value = held.Length == 0 ? "$v" : $"{held} = $v";
        var text = $"{{ get {Value}() {{ return {(held.Length == 0 ? variable : held)}; }}, "
            + $"set {Value}($v) {{ {copies}{variable} = {value}; }} }}";
        return taken.Count == 0
            ? JsExpr.Opaque(text)
            : JsExpr.Call(JsExpr.Arrow(string.Join(", ", names), JsExpr.Opaque($"({text})")), taken);
    }
}
