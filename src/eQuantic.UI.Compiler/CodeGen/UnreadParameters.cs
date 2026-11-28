using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The names a function's parameters cross as, where the runtime's <c>tsc</c> runs with <c>noUnusedParameters</c>
/// (TS6133). A parameter its body never mentions takes an underscore in front, a name TypeScript leaves alone, and
/// keeps its place, so the function keeps its arity and every argument lands where C# puts it: an app's
/// <c>hasFocus =&gt; _heard++</c> handed to a callback that passes one was refused as it was written (#1992). One
/// rule for a method, a local function, a lambda and an anonymous method, where a method had it and the others kept
/// the name.
/// <para>
/// A mention is a name the body reads, by its value: a search of the body's TEXT found <c>class</c> inside a
/// function <c>_class</c>, and <c>@class</c> nowhere a body reads it as <c>class</c> (#704). The underscore meets no
/// name the function already holds: an unread <c>y</c> beside a read <c>_y</c>, or beside a body's own
/// <c>int _y</c>, is <c>__y</c>, never a second <c>_y</c>, which no module parses. A name that starts with an
/// underscore already keeps it unless something holds it, so the two discards of <c>(_, _) =&gt; 0</c> are
/// <c>_</c> and <c>__</c>.
/// </para>
/// </summary>
internal sealed class UnreadParameters
{
    private readonly HashSet<string> _mentioned;
    private readonly HashSet<string> _taken;

    private UnreadParameters(HashSet<string> mentioned, HashSet<string> taken)
    {
        _mentioned = mentioned;
        _taken = taken;
    }

    /// <summary>The names of <paramref name="parameters"/>, the ones a function's signature declares, around
    /// <paramref name="body"/>, its block or its expression.</summary>
    public static UnreadParameters Of(IEnumerable<ParameterSyntax> parameters, SyntaxNode? body)
    {
        var mentioned = body?.DescendantNodesAndSelf()
            .OfType<IdentifierNameSyntax>()
            .Select(identifier => identifier.Identifier.ValueText)
            .ToHashSet(StringComparer.Ordinal) ?? [];
        // The names the underscore must not meet: those the read parameters keep and every name the body declares
        // or reads. The unread ones join them as each takes its own.
        var taken = parameters.Where(parameter => mentioned.Contains(parameter.Identifier.ValueText))
            .Select(parameter => parameter.Identifier.ValueText)
            .Concat(body?.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                .Select(token => token.ValueText) ?? [])
            .Select(name => name.ToJsIdentifier())
            .ToHashSet(StringComparer.Ordinal);
        return new UnreadParameters(mentioned, taken);
    }

    /// <summary>The name <paramref name="parameter"/> crosses as. Asked once a parameter, in the signature's order.</summary>
    public string NameOf(ParameterSyntax parameter)
    {
        var name = parameter.Identifier.ValueText.ToJsIdentifier();
        if (_mentioned.Contains(parameter.Identifier.ValueText)) return name;
        if (name.StartsWith('_') && _taken.Add(name)) return name;
        do name = "_" + name;
        while (!_taken.Add(name));
        return name;
    }
}
