using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// A <c>partial</c> type is ONE type, whatever number of declarations it is written in, and its twin is written from
/// every one of them (#3287). eqc wrote a module for each declaration and kept the first, so a page whose <c>Build</c>
/// stood in a second file had none, and a call of a member of the other half threw in the browser.
/// <para>
/// So the type's module is written once, from the declaration C# reads its constructor from
/// (<see cref="WrittenFrom"/>), and every pass that writes or judges it reads the members, the attributes and the base of
/// all of them here. A half in another file is bound by that file's model, which <see cref="ModelOf"/> answers.
/// </para>
/// </summary>
internal static class DividedTypeExtensions
{
    /// <summary>Every declaration of <paramref name="type"/>, in the order C# reads them, or itself alone for a type that is
    /// not <c>partial</c>. A host with no compilation knows those of the type's own file.</summary>
    internal static IReadOnlyList<TypeDeclarationSyntax> Halves(this TypeDeclarationSyntax type, SemanticModel? model)
    {
        if (!type.Modifiers.Any(SyntaxKind.PartialKeyword)) return [type];
        var halves = model.ModelOf(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol symbol
            ? symbol.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>().ToList()
            : type.SyntaxTree.GetRoot().DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
                .OfType<TypeDeclarationSyntax>().Where(other => other.IsKind(type.Kind()) && other.Modifiers.Any(SyntaxKind.PartialKeyword)
                    && Parser.ComponentParser.ClrIdentity(other) == Parser.ComponentParser.ClrIdentity(type)).ToList();
        return halves.Count > 1 ? halves : [type];
    }

    /// <summary>The declaration <paramref name="type"/>'s module is written from: the one that holds its primary
    /// constructor's parameters, which C# allows on one alone, or the first. Of an interface, the first that holds a static
    /// its module is written for (<see cref="InterfaceStatics"/>).</summary>
    internal static TypeDeclarationSyntax WrittenFrom(this TypeDeclarationSyntax type, SemanticModel? model)
    {
        var halves = type.Halves(model);
        return halves.FirstOrDefault(half => half.ParameterList is not null || half is InterfaceDeclarationSyntax face && InterfaceStatics.AreWritten(face))
            ?? halves[0];
    }

    /// <summary>Whether <paramref name="type"/> is the declaration its module is written from.</summary>
    internal static bool IsWrittenFrom(this TypeDeclarationSyntax type, SemanticModel? model) => type.WrittenFrom(model) == type;

    /// <summary>Whether one of <paramref name="type"/>'s halves says <paramref name="modifier"/>, which C# then holds of
    /// the whole type: <c>static</c>, <c>abstract</c>, <c>sealed</c>.</summary>
    internal static bool Says(this TypeDeclarationSyntax type, SyntaxKind modifier, SemanticModel? model) =>
        type.Halves(model).Any(half => half.Modifiers.Any(modifier));

    /// <summary>Every member <paramref name="type"/> declares, in whichever of its halves.</summary>
    internal static IEnumerable<MemberDeclarationSyntax> AllMembers(this TypeDeclarationSyntax type, SemanticModel? model) =>
        type.Halves(model).SelectMany(half => half.Members);

    /// <summary>Every attribute written on <paramref name="type"/>, on whichever of its halves.</summary>
    internal static IEnumerable<AttributeSyntax> AllAttributes(this TypeDeclarationSyntax type, SemanticModel? model) =>
        type.Halves(model).SelectMany(half => half.AttributeLists).SelectMany(list => list.Attributes);

    /// <summary>What <paramref name="type"/> lists after its colon, on whichever of its halves: the base a primary
    /// constructor hands arguments first, as C# has it first in a list, then the rest as they are written. A class's base
    /// is the first of them only where its half names one, which a caller asks of the model.</summary>
    internal static IReadOnlyList<BaseTypeSyntax> AllBases(this TypeDeclarationSyntax type, SemanticModel? model) =>
        [.. type.Halves(model).SelectMany(half => half.BaseList?.Types ?? default)
            .OrderBy(listed => IsTheClass(listed, model) ? 0 : 1)];

    /// <summary>Which of <paramref name="halves"/> holds <paramref name="node"/>, by its place: C# runs what a type starts
    /// half by half, and in a half from top to bottom.</summary>
    internal static int PlaceOf(this IReadOnlyList<TypeDeclarationSyntax> halves, SyntaxNode node)
    {
        var at = 0;
        while (at < halves.Count - 1 && !(halves[at].SyntaxTree == node.SyntaxTree && halves[at].Span.Contains(node.Span))) at++;
        return at;
    }

    /// <summary>The file a message told at <paramref name="at"/> names: <paramref name="sourcePath"/>, which is
    /// <paramref name="type"/>'s, or the other half's.</summary>
    internal static string FileOf(this TypeDeclarationSyntax type, SyntaxNodeOrToken at, string sourcePath) =>
        at.SyntaxTree is not { FilePath.Length: > 0 } tree || tree == type.SyntaxTree ? sourcePath : tree.FilePath;

    /// <summary>Where <paramref name="earlier"/> is, as a message told at <paramref name="later"/> says it: its line, and
    /// its file where that is another half's.</summary>
    internal static string LineOf(this SyntaxToken earlier, SyntaxToken later)
    {
        var line = $"line {earlier.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";
        return earlier.SyntaxTree == later.SyntaxTree ? line : $"{Path.GetFileName(earlier.SyntaxTree!.FilePath)} {line}";
    }

    /// <summary>Whether <paramref name="at"/> is written in one of <paramref name="halves"/>.</summary>
    internal static bool Hold(this IReadOnlyList<TypeDeclarationSyntax> halves, Location at) =>
        halves.Any(half => at.SourceTree == half.SyntaxTree && half.Span.Contains(at.SourceSpan));

    private static bool IsTheClass(BaseTypeSyntax listed, SemanticModel? model) =>
        listed is PrimaryConstructorBaseTypeSyntax
        || model.ModelOf(listed)?.GetTypeInfo(listed.Type).Type is { TypeKind: TypeKind.Class };

    /// <summary>The model that binds <paramref name="node"/>: this one, or its file's from the same build. Null where there
    /// is none, a node no file holds among them.</summary>
    internal static SemanticModel? ModelOf(this SemanticModel? model, SyntaxNode node) =>
        model is null || ReferenceEquals(model.SyntaxTree, node.SyntaxTree) ? model : model.Compilation.ModelOf(node.SyntaxTree);
}
