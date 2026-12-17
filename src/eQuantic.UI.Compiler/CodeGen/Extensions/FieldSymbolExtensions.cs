using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// What reading a field does, asked of its symbol.
/// </summary>
internal static class FieldSymbolExtensions
{
    /// <summary>
    /// Whether reading <paramref name="field"/> runs nothing that could be seen, so that where a read stands among
    /// the arguments of a call is no matter (#2470): a static field that is read-only and no constant, of a type
    /// that is <c>beforefieldinit</c> (<see cref="IsInitializedAtAnyTimeBeforeItsFirstRead"/>). The runtime is then free
    /// to run the type's initializers at any time before the first read (ECMA-335, II.10.5.3.2), and the field holds one
    /// value from then on, which nothing written beside the read can change. A type that declares a static constructor
    /// runs it at the first read, so a read among the arguments is where it runs; a field that is not read-only is
    /// changed by what runs after it.
    /// </summary>
    public static bool RunsNothingWhenRead(this IFieldSymbol field) =>
        field is { IsStatic: true, IsReadOnly: true, IsConst: false, ContainingType: { } type }
        && type.IsInitializedAtAnyTimeBeforeItsFirstRead();

    /// <summary>
    /// Whether the runtime may initialize <paramref name="type"/> at any time before its first static read: it is
    /// <c>beforefieldinit</c>, which the C# compiler sets on a type that declares no static constructor of its own.
    /// A type of source says it through its declarations. A type read from an assembly says it through the flag the
    /// image carries, since the field initializers of EVERY type, declared constructor or none, are a static
    /// constructor there. An image that cannot be read answers no: the read keeps its place.
    /// </summary>
    public static bool IsInitializedAtAnyTimeBeforeItsFirstRead(this INamedTypeSymbol type)
    {
        type = type.OriginalDefinition;
        if (type.DeclaringSyntaxReferences.Length > 0)
            return type.StaticConstructors.All(constructor => constructor.IsImplicitlyDeclared);
        if (type.ContainingModule?.GetMetadata() is not { } module || type.MetadataToken == 0) return false;
        var reader = module.GetMetadataReader();
        var handle = MetadataTokens.EntityHandle(type.MetadataToken);
        return handle.Kind == HandleKind.TypeDefinition
            && reader.GetTypeDefinition((TypeDefinitionHandle)handle).Attributes.HasFlag(TypeAttributes.BeforeFieldInit);
    }
}
