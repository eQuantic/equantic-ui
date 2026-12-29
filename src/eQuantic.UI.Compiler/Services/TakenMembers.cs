using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What a type takes of the interfaces it implements, for a rule that asks a mark of it (#2817). An interface has no module but
/// its statics', so a mark on one of its members is asked where a type that crosses takes the interface: the type's twin holds
/// the default, or the body that answers the contract.
/// </summary>
internal static class TakenMembers
{
    /// <summary>The members the interfaces of <paramref name="type"/> declare in source, the app's or a project's it
    /// references, without the statics a module of the interface's own holds.</summary>
    internal static IEnumerable<MemberDeclarationSyntax> Declared(INamedTypeSymbol type) =>
        type.AllInterfaces.SelectMany(face => face.OriginalDefinition.ReadDeclarations())
            .Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>()
            .SelectMany(face => face.Members)
            .Where(member => member is not BaseTypeDeclarationSyntax && !InterfaceStatics.Holds(member));

    /// <summary>The methods and the accessors of the interfaces <paramref name="type"/> takes from a compiled package, each with
    /// the body the app writes to answer it. The package's mark is in no source of the build, and the app's body crosses. A
    /// default of the package's has no source to cross, and an abstract member no body: each heir is asked of the one it writes.</summary>
    internal static IEnumerable<(IMethodSymbol Contract, IMethodSymbol Written, SyntaxNode Code)> OfPackages(INamedTypeSymbol type) =>
        from face in type.AllInterfaces
        where !face.OriginalDefinition.ReadDeclarations().Any()
        from contract in face.GetMembers().OfType<IMethodSymbol>()
        let written = type.FindImplementationForInterfaceMember(contract) is IMethodSymbol answer ? Run(type, answer) : null
        let code = written?.OriginalDefinition.ReadDeclarations().FirstOrDefault()?.GetSyntax()
        where code is not null && !written.IsAbstract
        select (contract, written, code);

    /// <summary>The method that runs where <paramref name="method"/> is called on a <paramref name="type"/>: the last override of
    /// it on the way down. C# answers an interface with the method of the class that names it, whatever an heir writes over it.</summary>
    private static IMethodSymbol Run(INamedTypeSymbol type, IMethodSymbol method)
    {
        for (var at = type; at is not null; at = at.BaseType)
            foreach (var member in at.GetMembers(method.Name).OfType<IMethodSymbol>())
                for (var over = member.OverriddenMethod; over is not null; over = over.OverriddenMethod)
                    if (SymbolEqualityComparer.Default.Equals(over, method))
                        return member;
        return method;
    }
}
