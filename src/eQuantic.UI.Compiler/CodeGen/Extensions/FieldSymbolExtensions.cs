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
    /// with no static constructor of its own. Such a type is <c>beforefieldinit</c>, so the runtime is free to run its
    /// initializers at any time before the first read (ECMA-335, II.10.5.3.2), and the field holds one value from
    /// then on, which nothing written beside the read can change. A type that declares a static constructor runs it
    /// at the first read, so a read among the arguments is where it runs; a field that is not read-only is changed
    /// by what runs after it. A type read from metadata that has a static constructor is read as having one.
    /// </summary>
    public static bool RunsNothingWhenRead(this IFieldSymbol field) =>
        field is { IsStatic: true, IsReadOnly: true, IsConst: false, ContainingType: { } type }
        && type.StaticConstructors.All(constructor => constructor.IsImplicitlyDeclared);
}
