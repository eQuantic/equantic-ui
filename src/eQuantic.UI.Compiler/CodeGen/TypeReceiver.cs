using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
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
        if (type.TypeKind == TypeKind.Interface)
        {
            // A static is reached on the interface that DECLARES it: C# finds a base interface's through a derived
            // one's name (`ISquare.Of(2)` for `IShape.Of`), and their modules do not extend each other (#2655).
            if (named.Parent is MemberAccessExpressionSyntax read && read.Expression == named
                && context.SemanticHelper.GetSymbol(read.Name) is { IsStatic: true } member
                && member.ContainingType is { TypeKind: TypeKind.Interface } declaring)
            {
                type = declaring;
                // One declared inside a type that stays on the server has no module, whatever name reaches it.
                if (type.ReportIfKeptOut(named, context)) return JsExpr.Identifier("undefined");
            }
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
}
