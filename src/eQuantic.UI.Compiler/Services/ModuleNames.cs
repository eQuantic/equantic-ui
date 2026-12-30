using eQuantic.UI.Compiler.CodeGen;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What a module is called, and which type it comes from: for a host that follows a module's imports back to the C# they
/// name, as the visual editor's preview does. The name is not the type's own: a nested type's holds its owner's
/// (<c>Outer$Inner</c>, #584), one in lower case takes a <c>$</c> (<c>item$</c>, #2919), and a static class that holds no
/// state is a module for each of its members (<c>Prices$net</c>, #2196).
/// </summary>
public static class ModuleNames
{
    /// <summary>The name of the module <paramref name="declaration"/> is written as.</summary>
    /// <param name="declaration">A type's declaration.</param>
    public static string Of(BaseTypeDeclarationSyntax declaration) => declaration.TwinTypeName();

    /// <summary>
    /// The types <paramref name="module"/> may come from, by the name <see cref="Of"/> gives each, the likeliest first: the
    /// type of that name, and then the one of which it is a member's.
    /// </summary>
    /// <param name="module">The name an import asks for.</param>
    public static IEnumerable<string> TypesOf(string module)
    {
        yield return module;
        for (var end = module.LastIndexOf('$'); end > 0; end = module.LastIndexOf('$', end - 1)) yield return module[..end];
    }
}
