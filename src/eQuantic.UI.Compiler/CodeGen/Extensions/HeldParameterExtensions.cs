using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The slot an instance holds a primary constructor's parameter in (<see cref="TypeDeclarationExtensions.HoldsParameter"/>):
/// its camelCased name, and one that names the type where the type inherits a member of that name (#2772).
/// <para>
/// C# keeps a captured parameter in a field of its own. <c>class Home(string title) : Shell(title)</c>, whose members read
/// <c>title</c>, over a <c>Shell</c> that has a <c>Title</c>, holds two values, and on one name the derived type's
/// constructor wrote its parameter over the property its base had set from it. So the parameter's slot is
/// <c>title$Home</c> there (<see cref="TwinName.HeldSlot"/>). The server names the value it sends for a page's captured
/// parameter by the same rule, over what reflection answers (<c>HydrationContract</c>).
/// </para>
/// <para>
/// An <c>HtmlElement</c>'s keeps the name whatever it inherits: its twin starts no field, and a member an initializer gives
/// the parameter to is read as what the parameter's name holds (#1541).
/// </para>
/// </summary>
internal static class HeldParameterExtensions
{
    /// <summary>The slot <paramref name="parameter"/>, one of a primary constructor's, is held in. A record's is its
    /// property, whose name it keeps.</summary>
    internal static string HeldSlot(this IParameterSymbol parameter)
    {
        var name = TwinName.Of(parameter.Name);
        return TwinName.HeldSlot(parameter.Name,
            parameter.ContainingType is { IsRecord: false } type
            && type.ResolveComponentBase() != ComponentBaseKind.HtmlElement && Inherits(type, name)
                ? type.TwinTypeName()
                : null);
    }

    /// <summary>The slot of a parameter by its declaration: by its name alone where no model binds it.</summary>
    internal static string HeldSlot(this ParameterSyntax parameter, SemanticModel? model) =>
        model?.SyntaxTree == parameter.SyntaxTree && model.GetDeclaredSymbol(parameter) is { } symbol
            ? symbol.HeldSlot()
            : TwinName.Of(parameter.Identifier.ValueText);

    /// <summary>Whether a base of <paramref name="type"/> has an instance member of the twin name
    /// <paramref name="name"/>, an indexer's methods and its own primary constructor's captured parameters included.</summary>
    private static bool Inherits(INamedTypeSymbol type, string name)
    {
        for (var holder = type.BaseType; holder is not null && holder.SpecialType != SpecialType.System_Object; holder = holder.BaseType)
        {
            foreach (var member in holder.GetMembers())
                if (!member.IsStatic && !member.IsImplicitlyDeclared && member switch
                    {
                        IPropertySymbol { IsIndexer: true } => name is Indexer.Get or Indexer.Set,
                        IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary } =>
                            TwinName.Of(member.Name) == name,
                        _ => false,
                    })
                    return true;
            if (holder.InstanceConstructors.SelectMany(constructor => constructor.Parameters)
                .Any(captured => TwinName.Of(captured.Name) == name && IsCaptured(captured)))
                return true;
        }
        return false;
    }

    /// <summary>Whether a base's parameter is its primary constructor's and one of its members reads it, which is when C#
    /// keeps a field for it and the server finds one. Asked of the model of the compilation that declares the base, another
    /// project's where another declares it: by name, a named argument (<c>Say(title: _head)</c>) and a parameter of a
    /// member's own read as the base's, and the two sides named one value apart.</summary>
    private static bool IsCaptured(IParameterSymbol parameter) =>
        parameter.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<ParameterSyntax>().FirstOrDefault() is { } declared
        && declared.Parent?.Parent is TypeDeclarationSyntax type and not RecordDeclarationSyntax
        && type.HoldsParameter(declared, (parameter.ContainingAssembly as ISourceAssemblySymbol)?.Compilation.ModelOf(declared.SyntaxTree));
}
