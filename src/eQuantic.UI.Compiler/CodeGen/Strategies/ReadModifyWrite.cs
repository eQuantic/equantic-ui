using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A read-modify-write the compiler spells out as <c>target = next(target)</c>: every increment and
/// compound assignment JavaScript's own <c>++</c> or <c>op=</c> would get wrong — a width that
/// wraps, a float that rounds, a char that steps its code unit, a Decimal, a user-defined operator.
/// JavaScript's own forms evaluate their target ONCE, and so does C#; the spelled-out one names it
/// twice. So the target's receiver and key become template parts, and the writer binds whichever
/// of them could be observed (<see cref="JsTemplate"/>): <c>values[i++] += 1.5f</c> steps <c>i</c>
/// once, and <c>Get().Value++</c> calls <c>Get</c> once. The right-hand side is a part too, never
/// spliced text, so nothing it contains is mistaken for a hole.
/// <para>
/// A target made only of plain names (<c>t</c>, <c>a[i]</c>, <c>h.F</c>) keeps the plain
/// <c>target = next(target)</c> it always had, and that is legal for a reason worth writing down,
/// because a right-hand side can reassign those names: <c>a[i] += (i = 1)</c>, <c>h.F += (h =
/// other).F</c>. JavaScript fixes an assignment's target (its receiver and its key) BEFORE the
/// right-hand side runs, which is C#'s order, and every <c>next</c> reads the current value before
/// its operands, left to right. So both reads name the element C# named. A <c>next</c> that read an
/// operand first would break that, and <c>ReadModifyWriteConformanceTests</c> fails for one.
/// </para>
/// </summary>
public static class ReadModifyWrite
{
    private const string Old = "$old";

    /// <summary>
    /// The write. <paramref name="next"/> builds the new value from the CURRENT one and from the
    /// <paramref name="operands"/>, each handed to it as a placeholder to use exactly once.
    /// <paramref name="answerOld"/> makes the expression answer the value BEFORE the write — a
    /// postfix step whose value is read — which no inverse recovers once the step has wrapped or
    /// rounded, so it is bound once.
    /// </summary>
    public static JsExpr Assign(JsExpr target, IReadOnlyList<JsExpr> operands,
        Func<JsExpr, IReadOnlyList<JsExpr>, JsExpr> next, bool answerOld, ConversionContext context)
    {
        var (place, parts) = Named(target);
        // `this` of a struct takes the state of the value (`this += by`), as `this = value` does: JavaScript gives it no other.
        if (place == "this")
        {
            var (state, values) = Spelled([], value => $"Object.assign(this, {value})", answerOld ? "this.$clone()" : "this",
                operands, next, answerOld, context);
            return JsExpr.Template(state, values);
        }

        if (!answerOld && parts.All(IsPlainRead))
            return JsExpr.Binary(target, "=", next(target, operands));

        var (text, all) = Spelled(parts, value => $"{place} = {value}", place, operands, next, answerOld, context);
        return JsExpr.Template(text, all);
    }

    /// <summary>
    /// A <c>??=</c>: <paramref name="value"/> written only where the target reads null. A target of plain names is
    /// <c>x ?? (x = y)</c>, a <c>??</c> the writer fences off from a <c>&amp;&amp;</c> or a <c>||</c> beside it, which
    /// JavaScript refuses to parse. Any other is JavaScript's own <c>??=</c>, which evaluates what the target is reached
    /// through once, as C# does (#2846).
    /// </summary>
    public static JsExpr Coalesce(JsExpr target, JsExpr value) => Named(target).Parts.All(IsPlainRead)
        ? JsExpr.Binary(target, "??", JsExpr.Group(JsExpr.Binary(target, "=", value)))
        : JsExpr.Binary(target, "??=", value);

    /// <summary>A target as the text that names it over what it is reached through, each a part of a template.</summary>
    internal static (string Text, List<JsExpr> Parts) Named(JsExpr target) => target switch
    {
        // `(a[i++]) += "x"` writes the element, whatever stands around it.
        JsGroup group => Named(group.Inner),
        JsIndex index => ("{0}[{1}]", [index.Target, index.IndexExpression]),
        JsMember member => ("{0}." + member.Name, [member.Target]),
        _ => (JsExprWriter.Write(target), []),
    };

    /// <summary>
    /// The write spelled out as a template's text over <paramref name="parts"/>, the operands appended
    /// to them: the value read from <paramref name="read"/>, the next one written by
    /// <paramref name="write"/> (whose text answers the value it writes), and the old one answered when
    /// asked for, bound once since no inverse recovers it. A <see cref="Place"/> writes a dictionary's
    /// entry and an indexer's through it: <c>m[k]++</c> on an entry .NET reads first, and throws for a key
    /// that is not there, where JavaScript read undefined, made NaN and created the key.
    /// </summary>
    internal static (string Text, List<JsExpr> Parts) Spelled(List<JsExpr> parts, Func<string, string> write, string read,
        IReadOnlyList<JsExpr> operands, Func<JsExpr, IReadOnlyList<JsExpr>, JsExpr> next, bool answerOld,
        ConversionContext context)
    {
        var holes = new List<JsExpr>();
        foreach (var operand in operands)
        {
            holes.Add(JsExpr.Callish("{" + parts.Count + "}"));
            parts.Add(operand);
        }

        var current = answerOld ? JsExpr.Identifier(Old) : JsExpr.Callish(read);
        var written = write(JsExprWriter.Write(next(current, holes)));
        var text = answerOld
            ? $"(({Old}) => ({written}, {Old}))({read})"
            : $"({written})";
        return (text, parts);
    }

    /// <summary>A part whose second read nobody can observe: a bare name or a literal — the
    /// writer's own inlining rule, so a target it would inline needs no template at all.</summary>
    private static bool IsPlainRead(JsExpr part) =>
        part is JsLiteral || part is JsIdentifier { Name: var name } && !name.Contains('.');
}
