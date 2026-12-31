using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The slot an instance holds a primary constructor's parameter in (<see cref="TypeDeclarationExtensions.HoldsParameter"/>):
/// its camelCased name and the type that captures it, <c>title$Home</c> (<see cref="TwinName.HeldSlot"/>).
/// <para>
/// C# keeps a captured parameter in a field of its own, which no other member shares: not a base's <c>Title</c>, which
/// <c>class Home(string title) : Shell(title)</c> wrote its parameter over (#2772), not a <c>Title</c> a type derived from
/// it declares, in another project maybe, which was written over the parameter (#2866), and not one of the type's own. So
/// the slot always names the type, and nothing is asked of its bases or of what derives from it. The server names the
/// value it sends for a page's captured parameter by the same rule (<c>HydrationContract</c>).
/// </para>
/// <para>
/// An <c>HtmlElement</c>'s keeps the name: its twin starts no field, and a member an initializer gives the parameter to is
/// read as what the parameter's name holds (#1541).
/// </para>
/// </summary>
internal static class HeldParameterExtensions
{
    /// <summary>The slot <paramref name="parameter"/>, one of a primary constructor's, is held in. A record's is its
    /// property, whose name it keeps.</summary>
    internal static string HeldSlot(this IParameterSymbol parameter) =>
        parameter.ContainingType is { IsRecord: false } type && type.ResolveComponentBase() != ComponentBaseKind.HtmlElement
            ? TwinName.HeldSlot(parameter.Name, type.TwinTypeName())
            : TwinName.Of(parameter.Name);

    /// <summary>The slot of a parameter by its declaration: by its name alone where no model binds it.</summary>
    internal static string HeldSlot(this ParameterSyntax parameter, SemanticModel? model) =>
        model?.SyntaxTree == parameter.SyntaxTree && model.GetDeclaredSymbol(parameter) is { } symbol
            ? symbol.HeldSlot()
            : TwinName.Of(parameter.Identifier.ValueText);
}
