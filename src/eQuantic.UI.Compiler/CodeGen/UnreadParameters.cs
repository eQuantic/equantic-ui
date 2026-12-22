using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The names a function's parameters cross as, where the runtime's <c>tsc</c> runs with <c>noUnusedParameters</c>
/// (TS6133). A parameter its body never reads takes an underscore in front, a name TypeScript leaves alone, and keeps
/// its place, so the function keeps its arity and every argument lands where C# puts it: an app's
/// <c>hasFocus =&gt; _heard++</c> handed to a callback that passes one was refused as it was written (#1992). One rule
/// for a method, a local function, a lambda and an anonymous method, where a method had it and the others kept the
/// name.
/// <para>
/// A read is asked of the model: a name in the body that binds to the parameter. A name that binds to something else
/// is not one, so a member of the same name (<c>state.hasFocus</c>), a named argument (<c>Reset(count: 0)</c>) and a
/// nested function's own parameter leave the parameter unread. A name the model cannot bind is a read, and where there
/// is no model the name alone decides, by its value: a search of the body's TEXT found <c>class</c> inside a function
/// <c>_class</c>, and <c>@class</c> nowhere a body reads it as <c>class</c> (#704). A <c>ref</c> parameter is always
/// read, since the object a by-reference function answers carries its value back (<see cref="OutParameters"/>).
/// </para>
/// <para>
/// The underscore meets no name the function already holds: an unread <c>y</c> beside a read <c>_y</c>, or beside a
/// body's own <c>int _y</c>, is <c>__y</c>, never a second <c>_y</c>, which no module parses. A name that starts with an
/// underscore already keeps it unless something holds it, so the two discards of <c>(_, _) =&gt; 0</c> are <c>_</c>
/// and <c>__</c>.
/// </para>
/// </summary>
internal sealed class UnreadParameters
{
    private readonly HashSet<ParameterSyntax> _read;
    private readonly HashSet<string> _taken;

    private UnreadParameters(HashSet<ParameterSyntax> read, HashSet<string> taken)
    {
        _read = read;
        _taken = taken;
    }

    /// <summary>The names of a function's parameters around its body.</summary>
    /// <param name="parameters">The parameters the function's signature declares.</param>
    /// <param name="body">The function's block or its expression.</param>
    /// <param name="symbolOf">The symbol a name in the body binds to, or null where it cannot be bound.</param>
    /// <param name="declaredOf">The symbol a parameter declares, or null where there is no model to ask.</param>
    public static UnreadParameters Of(IEnumerable<ParameterSyntax> parameters, SyntaxNode? body,
        Func<SyntaxNode, ISymbol?> symbolOf, Func<SyntaxNode, ISymbol?> declaredOf)
    {
        // A named argument's label is no read, even of the parameter whose name it is, in a call the function makes to
        // itself (`Reset(count: 0)` inside `Reset`).
        var names = body?.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Where(name => name.Parent is not NameColonSyntax).ToList() ?? [];
        var read = new HashSet<ParameterSyntax>();
        foreach (var parameter in parameters)
        {
            if (OutParameters.IsByReference(parameter)) { read.Add(parameter); continue; }
            var value = parameter.Identifier.ValueText;
            var declared = declaredOf(parameter);
            if (names.Any(name => name.Identifier.ValueText == value
                    && (declared is null || symbolOf(name) is not { } bound
                        || SymbolEqualityComparer.Default.Equals(bound, declared))))
                read.Add(parameter);
        }
        // The names the underscore must not meet: those the read parameters keep and every name the body declares
        // or reads. The unread ones join them as each takes its own.
        var taken = read.Select(parameter => parameter.Identifier.ValueText)
            .Concat(body?.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                .Select(token => token.ValueText) ?? [])
            .Select(name => name.ToJsIdentifier())
            .ToHashSet(StringComparer.Ordinal);
        return new UnreadParameters(read, taken);
    }

    /// <summary>The name <paramref name="parameter"/> crosses as. Asked once a parameter, in the signature's order.</summary>
    public string NameOf(ParameterSyntax parameter)
    {
        var name = parameter.Identifier.ValueText.ToJsIdentifier();
        if (_read.Contains(parameter)) return name;
        if (name.StartsWith('_') && _taken.Add(name)) return name;
        do name = "_" + name;
        while (!_taken.Add(name));
        return name;
    }
}
