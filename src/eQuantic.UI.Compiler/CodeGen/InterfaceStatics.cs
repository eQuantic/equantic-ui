using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The statics an interface declares (#2655). The interface itself erases, but <c>IShape.Of("dot")</c> is a call of
/// a method with a body, and a page that made it threw, the build having said nothing: no module held the method. So
/// an interface that declares a static is written as a static class is, a module holding a class of those statics and
/// of nothing else: its instance members are the types' that implement it, and a default one is written into each
/// (<see cref="DefaultMemberWriter"/>).
/// <para>
/// A <c>static abstract</c> or <c>static virtual</c> member is no static of the interface's: C# reaches one through
/// a type parameter alone, never by the interface's name. An interface of this kind and one a constraint names
/// (<see cref="InterfaceTwin"/>), which declares no static, never share a module's name.
/// </para>
/// </summary>
internal static class InterfaceStatics
{
    /// <summary>Whether <paramref name="declaration"/>'s statics are written: it declares one, and it crosses.</summary>
    internal static bool AreWritten(InterfaceDeclarationSyntax declaration) =>
        declaration.Members.Any(member => member is not ConstructorDeclarationSyntax && Holds(member))
        && !PlainClassModule.IsServerOnlyDeclaration(declaration)
        && !declaration.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => attribute.IsNamed("RuntimeProvided"))
        && PlainClassModule.OwnersCross(declaration);

    /// <summary>Whether <paramref name="type"/> is an interface of the source whose statics are written.</summary>
    internal static bool AreWritten(INamedTypeSymbol type) => DeclarationOf(type) is not null;

    /// <summary>The name of the module that holds <paramref name="type"/>'s statics, its owners' and its own (#584),
    /// or null for a type that has none.</summary>
    internal static string? NameOf(INamedTypeSymbol type) => DeclarationOf(type)?.TwinTypeName();

    /// <summary>Whether <paramref name="member"/> of an interface is one its module holds.</summary>
    internal static bool Holds(MemberDeclarationSyntax member) =>
        member is not BaseTypeDeclarationSyntax
        && member.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword) || modifier.IsKind(SyntaxKind.ConstKeyword))
        && !member.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AbstractKeyword) || modifier.IsKind(SyntaxKind.VirtualKeyword))
        // `static int IZero.Zero => 0;` implements another interface's static abstract member.
        && member is not (MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null }
            or BasePropertyDeclarationSyntax { ExplicitInterfaceSpecifier: not null }
            or OperatorDeclarationSyntax { ExplicitInterfaceSpecifier: not null }
            or ConversionOperatorDeclarationSyntax { ExplicitInterfaceSpecifier: not null });

    /// <summary>What a scan of <paramref name="type"/>'s module reads: the declaration, or, of an interface, the
    /// statics alone, since a type only an instance member names is no part of the module.</summary>
    internal static IEnumerable<SyntaxNode> Written(TypeDeclarationSyntax type) =>
        type is InterfaceDeclarationSyntax ? type.TwinMembers() : [type];

    private static InterfaceDeclarationSyntax? DeclarationOf(INamedTypeSymbol type) =>
        type.TypeKind == TypeKind.Interface
            ? type.OriginalDefinition.ReadDeclarations().Select(reference => reference.GetSyntax())
                .OfType<InterfaceDeclarationSyntax>().FirstOrDefault(AreWritten)
            : null;
}
