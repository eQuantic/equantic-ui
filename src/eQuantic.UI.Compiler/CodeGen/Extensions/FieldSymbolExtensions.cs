using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// What reading a field does, asked of its symbol.
/// </summary>
internal static class FieldSymbolExtensions
{
    /// <summary>
    /// Whether reading <paramref name="field"/> runs nothing that could be seen, whenever the read stands among the
    /// arguments of a call (#2470): a static field that is read-only and no constant, of a type whose initialization
    /// shows nowhere. The field holds one value from the first read on, which nothing written beside the read can
    /// change, and the type's initializer does one of two things:
    /// <list type="bullet">
    /// <item>It is not observable. .NET runs the initializer of a type with no static constructor (<c>beforefieldinit</c>)
    /// at any time before the first read (ECMA-335, II.10.5.3.2), and the twin runs it at the first read when the
    /// type's statics are not plain fields (<see cref="TypeInitializer.Orders"/>), so an initializer that does
    /// something (a call, a throw) lands, on the twin, after the arguments written after the read, which .NET never
    /// does. A type of source is exempt only when the emitter keeps its statics as plain fields, by the very
    /// predicate it asks; a type read from an assembly only when its initializer only builds values
    /// (<see cref="ConstructionsOnly"/>), which runs the same whenever it runs.</item>
    /// <item>It runs at the first read, which is what a static constructor does: that read keeps its place.</item>
    /// </list>
    /// A field that is not read-only is changed by what runs after it, and a read inside the type's own initializers
    /// may see a write that follows it, so both keep their place.
    /// </summary>
    /// <param name="field">The field read.</param>
    /// <param name="compilation">The compilation that references the field's assembly or holds its source.</param>
    public static bool RunsNothingWhenRead(this IFieldSymbol field, Compilation compilation) =>
        field is { IsStatic: true, IsReadOnly: true, IsConst: false, ContainingType: { } type }
        && type.OriginalDefinition is var definition
        && (definition.DeclaringSyntaxReferences.Length > 0
            ? KeepsPlainStatics(definition, compilation)
            : BuildsValuesOnly(definition, compilation));

    /// <summary>Whether the emitter writes the statics of the type as plain fields: its one declaration is in a
    /// tree the compilation has a model for, and <see cref="TypeInitializer.Orders"/> says no. The declaration is
    /// read through <see cref="SymbolSources"/>, so a served eqc compiles the module again when it changes.</summary>
    private static bool KeepsPlainStatics(INamedTypeSymbol type, Compilation compilation) =>
        type.ReadDeclarations() is [{ } reference]
        && reference.GetSyntax() is TypeDeclarationSyntax declaration
        && compilation.ModelOf(declaration.SyntaxTree) is not null
        && !TypeInitializer.Orders(declaration, node => compilation.ModelOf(node.SyntaxTree));

    /// <summary>Whether a type read from an assembly is <c>beforefieldinit</c> and its static constructor only builds
    /// values. The IL is read from the file the compilation references; none to read answers no.</summary>
    private static bool BuildsValuesOnly(INamedTypeSymbol type, Compilation compilation)
    {
        if (type.MetadataToken == 0) return false;
        if (compilation.GetMetadataReference(type.ContainingAssembly) is not PortableExecutableReference { FilePath: { } path }
            || !File.Exists(path))
            return false;
        using var stream = File.OpenRead(path);
        using var image = new PEReader(stream);
        if (!image.HasMetadata) return false;
        var handle = MetadataTokens.EntityHandle(type.MetadataToken);
        return handle.Kind == HandleKind.TypeDefinition
            && image.GetMetadataReader().GetTypeDefinition((TypeDefinitionHandle)handle).Attributes.HasFlag(TypeAttributes.BeforeFieldInit)
            && new ConstructionsOnly(image).Holds((TypeDefinitionHandle)handle);
    }
}
