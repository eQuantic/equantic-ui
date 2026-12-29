using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A dictionary read through <c>IDictionary&lt;K, V&gt;</c> or <c>IReadOnlyDictionary&lt;K, V&gt;</c>, or through a type parameter
/// held to one: the runtime's class, or a class of the app's own, which answers by its own members. Taken for the runtime's whatever
/// it was, an app's dictionary was asked for a <c>get</c> and a <c>has</c> it does not have, and threw at every member but its loop
/// (#3288). The runtime tells the two apart where the value is read (<see cref="Eq.DictionaryOf"/>).
/// </summary>
internal static class DictionaryFace
{
    /// <summary>Whether <paramref name="type"/> is one of the two interfaces, an interface of the app's that extends one, or a type
    /// parameter held to either: a value of it may be a dictionary of the app's own.</summary>
    public static bool Is(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol { TypeKind: TypeKind.Interface } => type.IsDictionary() || Extends(type),
        ITypeParameterSymbol parameter => parameter.ConstraintTypes.Any(Is),
        _ => false,
    };

    /// <summary>Whether an extension of .NET's over the two interfaces takes a value of <paramref name="type"/> as one of them: a
    /// class of the app's that is one, beside what <see cref="Is"/> names.</summary>
    public static bool IsTakenAsOne(ITypeSymbol? type) =>
        Is(type) || type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } && !BoundaryShape.IsPlatform(type) && Extends(type);

    private static bool Extends(ITypeSymbol type) => type.AllInterfaces.Any(each => each.IsDictionary());

    /// <summary>What <paramref name="dictionary"/> is asked through: itself, or, through a face, whichever it holds.</summary>
    public static JsExpr Receiver(ExpressionSyntax dictionary, ConversionContext context) =>
        Of(context.Converter.ConvertIr(dictionary), context.SemanticHelper.GetType(dictionary), context);

    /// <summary>The same, of a value of <paramref name="type"/> written as <paramref name="dictionary"/>.</summary>
    public static JsExpr Of(JsExpr dictionary, ITypeSymbol? type, ConversionContext context)
    {
        if (!IsTakenAsOne(type)) return dictionary;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.DictionaryOf), dictionary);
    }
}
