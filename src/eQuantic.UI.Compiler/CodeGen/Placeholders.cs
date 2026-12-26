using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The nodes a lowering builds to stand for a value it has translated already, in an access it hands the converter: what a
/// property pattern reads a member off is one (<see cref="PatternConverter"/>).
/// <para>
/// A placeholder is none of the app's C#, and its value is all it is. So the node carries its mark into every tree it is
/// built into, and the dispatcher answers it from here before it asks anything of what is held around it
/// (<see cref="HeldNodes"/>) or of a strategy. The value used to be left in the module's cache, which is not read inside a
/// <c>?.</c> tail, and the page read a name nothing declares (#3061).
/// </para>
/// </summary>
internal sealed class Placeholders
{
    private const string Mark = "eq.placeholder";

    // No JavaScript binds it and no C# is spelled so: one written by its name stops the bundle, where a name JavaScript allows
    // threw in the page. An @ in front would not do, since it comes off a name as C#'s own (JsNames.Untaken).
    private const string Name = "#placeholder";

    private readonly Dictionary<SyntaxAnnotation, JsExpr> _values = [];

    /// <summary>A node that stands for <paramref name="value"/>, wherever it is built into.</summary>
    public ExpressionSyntax For(JsExpr value)
    {
        var mark = new SyntaxAnnotation(Mark);
        _values.Add(mark, value);
        return SyntaxFactory.IdentifierName(Name).WithAdditionalAnnotations(mark);
    }

    /// <summary>The value <paramref name="node"/> stands for, or null where it is no placeholder.</summary>
    public JsExpr? ValueOf(SyntaxNode node) =>
        node.GetAnnotations(Mark).FirstOrDefault() is { } mark ? _values[mark] : null;

    /// <summary>Drops what belonged to the previous emission.</summary>
    public void Reset() => _values.Clear();
}
