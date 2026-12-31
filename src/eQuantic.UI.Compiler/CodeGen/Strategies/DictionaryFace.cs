using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A dictionary read through <c>IDictionary&lt;K, V&gt;</c> or <c>IReadOnlyDictionary&lt;K, V&gt;</c>, or through a type parameter
/// held to one: the runtime's class, or a class of the app's own, which answers by its own members. Taken for the runtime's whatever
/// it was, an app's dictionary was asked for a <c>get</c> and a <c>has</c> it does not have, and threw or answered <c>undefined</c>
/// at every member but its loop (#3288). The runtime tells the two apart where the value is read (<see cref="Eq.DictionaryOf"/>).
/// </summary>
internal static class DictionaryFace
{
    /// <summary>Whether <paramref name="type"/> is one of the two interfaces, an interface of the app's that extends one, or a type
    /// parameter held to either: a value of it may be a dictionary of the app's own.</summary>
    public static bool Is(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol { TypeKind: TypeKind.Interface } => type.IsDictionary() || !BoundaryShape.IsPlatform(type) && Extends(type),
        ITypeParameterSymbol parameter => parameter.ConstraintTypes.Any(Is),
        _ => false,
    };

    /// <summary>Whether a value of <paramref name="type"/> is read as a dictionary, .NET's own or either interface.</summary>
    public static bool IsRead(ITypeSymbol? type) => type.IsDictionary() || Is(type);

    /// <summary>Whether a value of <paramref name="type"/> is one of .NET's dictionaries, and so of the runtime's classes, whatever it holds.</summary>
    public static bool IsTheRuntimes(ITypeSymbol? type) => type.IsDictionary() && !Is(type);

    /// <summary>Whether an extension of .NET's over the two interfaces takes a value of <paramref name="type"/> as one of them: a
    /// class of the app's that is one, a struct behind a <c>?.</c> included, and a type parameter held to it, beside what
    /// <see cref="Is"/> names.</summary>
    public static bool IsTakenAsOne(ITypeSymbol? type) => type.UnwrapNullable() switch
    {
        INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named => !BoundaryShape.IsPlatform(named) && Extends(named),
        ITypeParameterSymbol parameter => parameter.ConstraintTypes.Any(IsTakenAsOne),
        _ => Is(type),
    };

    /// <summary>Whether <paramref name="member"/> is one .NET's dictionaries answer, their own, the collection's they are or
    /// <c>CollectionExtensions</c>', or one the model cannot name, where the receiver's type is all there is to go by. A member an
    /// interface of the app's adds to the two, or declares again, is the app's, and so is an extension of the app's: no
    /// type declared in the source, the app's or a project's it references, is the framework's, whatever namespace it is in.</summary>
    public static bool Answers(ISymbol? member) =>
        member is null
        || member.ContainingType is { } type
            && !type.Locations.Any(location => location.IsInSource)
            && (type.IsDictionary()
                || type.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_ICollection_T or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                || type.OriginalDefinition is { Name: "CollectionExtensions" } extensions
                    && extensions.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic");

    /// <summary>Reports and returns true when <paramref name="member"/>, read through a face or as an extension takes one, may reach
    /// a member that stays on the server (EQ2010): the member itself, or the ones .NET's extension asks of the dictionary.</summary>
    public static bool ReportIfOnTheServer(ISymbol? member, ExpressionSyntax? dictionary, SyntaxNode at, ConversionContext context)
    {
        if (member is null || dictionary is null || context.SemanticHelper.GetType(dictionary).UnwrapNullable() is not { } type || !IsTakenAsOne(type)) return false;
        if (member is not IMethodSymbol { IsExtensionMethod: true } extension) return member.ReportIfHostOnly(at, context, type);
        var over = ((extension.ReducedFrom ?? extension).Parameters[0].Type as INamedTypeSymbol)?.OriginalDefinition;
        string[] asked = extension.Name switch
        {
            "TryAdd" => ["ContainsKey", "Add"],
            "Remove" => ["TryGetValue", "Remove"],
            _ => ["TryGetValue"],
        };
        return over is not null && asked.SelectMany(name => over.GetMembers(name)).Any(each => each.ReportIfHostOnly(at, context, type));
    }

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
