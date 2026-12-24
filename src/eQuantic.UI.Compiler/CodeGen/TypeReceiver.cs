using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A type named where an expression goes, <c>Shelf.Fold</c> in <c>Shelf.Fold.Text(1)</c>: written by the name its
/// module exports, and imported by the symbol it binds, however the C# spells it. The spelling decided the import
/// once, and each spelling it did not know was a page that threw <c>Fold is not defined</c>: a name with part of its
/// namespace and a using alias (#625), and a name with its type arguments (#2650).
/// </summary>
internal static class TypeReceiver
{
    /// <summary>
    /// How <paramref name="named"/>, which binds <paramref name="type"/>, is written, or null for a type with no
    /// twin a module can import: an interface that declares no static, an enum, a .NET type, a host-only one. Those
    /// are left to the strategies that handle them however they are spelled.
    /// </summary>
    internal static JsExpr? Of(INamedTypeSymbol type, ExpressionSyntax named, ConversionContext context)
    {
        // A type the build writes no module for is refused here as it is by its bare name: `App.Model.Vault.Key()`
        // reached the app's own [ServerOnly] class through its namespace, which wrote `Vault` (#823), and
        // `Vault<int>.Key()` through its type arguments.
        if (type.ReportIfKeptOut(named, context)) return JsExpr.Identifier("undefined");
        if (DeclaringOf(type, named, context) is { } declaring)
        {
            // The module the C# names is evaluated first, though the text names the base's alone: a base whose own module
            // reaches the derived one, entered by the base, evaluates `class Kid extends Bag` before there is a Bag.
            if (type.TypeKind == TypeKind.Class && type.HasTwin() && !type.IsRuntimeProvided())
                context.NamedThrough.Add((type.TwinReference(), declaring.TwinReference()));
            type = declaring;
            // One declared inside a type that stays on the server has no module, whatever name reaches it.
            if (type.ReportIfKeptOut(named, context)) return JsExpr.Identifier("undefined");
        }
        if (type.TypeKind == TypeKind.Interface)
        {
            if (!InterfaceStatics.AreWritten(type)) return null;
        }
        else if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || !type.HasTwin()) return null;
        // A static generic class's member, and a generic interface's, is its closed type's (#1855): `Cache<int>.Keep(1)` is
        // `$eq.statics(Cache, 'int').keep(1)`.
        if (named.Parent is MemberAccessExpressionSyntax access && access.Expression == named
            && ClosedStatics.Home(type, context.SemanticHelper.GetSymbol(access.Name), named, context) is { } closed)
            return closed;
        type.RegisterIntroduced(context);
        // By its twin's name, which is not always its own: `App.Util.Math.Family()` wrote `Math.family()` under an
        // import of `Math$` (#890).
        return JsExpr.Identifier(type.TwinReference());
    }

    /// <summary>
    /// The type that declares the static read through <paramref name="named"/>, where it is another than
    /// <paramref name="type"/>, the one the C# names: C# finds a base class's static through a derived one's name, and
    /// a base interface's (#2655). There is one, the base's. Two interfaces' modules do not extend each other, and two
    /// classes do, so a read through the derived one found the base's until the first write, which made a static of its
    /// own on the derived class (#2885).
    /// <para>
    /// Two bases are left to the derived one's name. A generic class has one twin for all its closed types, whose statics .NET
    /// keeps apart (#2813): <c>Users : Store&lt;Users&gt;</c> and <c>Orders : Store&lt;Orders&gt;</c> count apart by the static each
    /// write makes of its own, and would share the one. And one whose name a local, a parameter or a loop's variable
    /// has there, <c>int Bag = 5; Kid.Count + Bag</c>, is not reached by it.
    /// </para>
    /// </summary>
    internal static INamedTypeSymbol? DeclaringOf(INamedTypeSymbol type, ExpressionSyntax named, ConversionContext context) =>
        named.Parent is MemberAccessExpressionSyntax access && access.Expression == named
        && context.SemanticHelper.GetSymbol(access.Name) is { IsStatic: true } and not INamedTypeSymbol and var member
        && member.ContainingType is { } declaring && !SymbolEqualityComparer.Default.Equals(declaring, type)
        && (type.TypeKind == TypeKind.Interface
            ? declaring.TypeKind == TypeKind.Interface
            : InheritsFrom(type, declaring) && !declaring.IsGenericType
                && !LocalFunctionName.IsBoundAt(named, declaring.TwinReference()))
            ? declaring
            : null;

    private static bool InheritsFrom(INamedTypeSymbol type, INamedTypeSymbol ancestor)
    {
        for (var above = type.BaseType; above is not null; above = above.BaseType)
            if (SymbolEqualityComparer.Default.Equals(above, ancestor)) return true;
        return false;
    }
}
