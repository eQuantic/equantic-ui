using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The C# that is read from somewhere else while the write or the call around it is converted: an expression the write
/// evaluated already, which its temporary answers (<see cref="Strategies.StorageWrite"/>), and what a <c>?.</c> tail names
/// from the binding it starts with, <c>.D</c> and <c>.D.Move</c> in <c>a?.D.Move(4)</c>, which is read off the receiver the
/// guard took.
/// <para>
/// The dispatcher asks here before anything else, so every strategy, and everything that asks for the translation of the
/// storage a value is in, reads what was evaluated and never evaluates it again. The translation of a node that reads
/// one holds only while it is held, so it is kept here and never in the module's cache.
/// </para>
/// </summary>
internal sealed class HeldNodes(ConversionContext context)
{
    private readonly Dictionary<SyntaxNode, JsExpr> _values = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<SyntaxNode> _positions = new(ReferenceEqualityComparer.Instance);
    private Dictionary<SyntaxNode, ExpressionSyntax> _guarded = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SyntaxNode, JsExpr> _translated = new(ReferenceEqualityComparer.Instance);

    /// <summary>What <paramref name="node"/> was evaluated to, or null where it was not.</summary>
    public JsExpr? Of(SyntaxNode node) =>
        _values.Count > 0 && _values.TryGetValue(context.SemanticHelper.Original(node), out var value) ? value : null;

    /// <summary>The position <paramref name="key"/> was evaluated to, one its array has, or null where it was not.</summary>
    public JsExpr? PositionOf(ExpressionSyntax key) =>
        _positions.Contains(context.SemanticHelper.Original(key)) ? Of(key) : null;

    /// <summary>What <paramref name="node"/>, which starts with a <c>?.</c> tail's first binding, is over the receiver the guard
    /// took, or null for any other node.</summary>
    public ExpressionSyntax? Guarded(ExpressionSyntax node) => _guarded.GetValueOrDefault(node);

    /// <summary>Whether a <c>?.</c> tail reads <paramref name="receiver"/>, what its guard tests, by its name again, where any
    /// other is in the temporary the guard assigned.</summary>
    public bool IsReadAgain(SyntaxNode receiver) => _guarded.Values.Any(over => ReferenceEquals(receiver, over switch
    {
        MemberAccessExpressionSyntax member => context.SemanticHelper.Original(member.Expression),
        ElementAccessExpressionSyntax element => context.SemanticHelper.Original(element.Expression),
        _ => null,
    }));

    /// <summary>Whether a <c>?.</c> tail is being converted, whose receiver was evaluated once, by its guard.</summary>
    public bool InATail => _guarded.Count > 0;

    /// <summary>Whether <paramref name="node"/> is written with something held here: by where the C# has it, and any that
    /// was built and stands for none of the C#'s, which nothing here can tell.</summary>
    public bool IsReadBy(SyntaxNode node)
    {
        if (_values.Count + _guarded.Count == 0) return false;
        var original = context.SemanticHelper.Original(node);
        return _values.Keys.Concat(_guarded.Keys).Any(held => !ReferenceEquals(held.SyntaxTree, original.SyntaxTree) || original.Span.Contains(held.Span));
    }

    /// <summary>The translation <paramref name="node"/> was given while what is held here was.</summary>
    public JsExpr? Translated(SyntaxNode node) => _translated.GetValueOrDefault(node);

    /// <summary>Keeps the translation of a node that reads something held here.</summary>
    public void Keep(SyntaxNode node, JsExpr translated) => _translated[node] = translated;

    /// <summary>Holds what <paramref name="node"/> was evaluated to, a <paramref name="position"/> of an array or any value.</summary>
    public void Hold(ExpressionSyntax node, JsExpr value, bool position)
    {
        _translated.Clear();
        _values[node] = value;
        if (position) _positions.Add(node);
    }

    /// <summary>Forgets what <paramref name="nodes"/> were evaluated to.</summary>
    public void Release(IEnumerable<ExpressionSyntax> nodes)
    {
        _translated.Clear();
        foreach (var node in nodes)
        {
            _values.Remove(node);
            _positions.Remove(node);
        }
    }

    /// <summary><paramref name="convert"/> with each node the C# has in <paramref name="guarded"/> read as what it is there,
    /// beside those of the tail around it.</summary>
    public T Over<T>(IEnumerable<KeyValuePair<SyntaxNode, ExpressionSyntax>> guarded, Func<T> convert)
    {
        var outer = _guarded;
        _translated.Clear();
        _guarded = new(outer, ReferenceEqualityComparer.Instance);
        foreach (var (node, over) in guarded) _guarded[node] = over;
        try
        {
            return convert();
        }
        finally
        {
            _translated.Clear();
            _guarded = outer;
        }
    }

    /// <summary>Drops what belonged to the previous emission.</summary>
    public void Reset()
    {
        _values.Clear();
        _positions.Clear();
        _guarded.Clear();
        _translated.Clear();
    }
}
