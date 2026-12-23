using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where a static member of a static generic class, or of a generic interface (#2655), is reached (#1855). C# keeps
/// one set of statics per closed type: <c>Cache&lt;int&gt;.Last</c> and <c>Cache&lt;string&gt;.Last</c> are two fields, each type initialized on its
/// own first use. The twin is one class for every type argument, so each closed type is an object the runtime
/// makes from the class once (<c>$eq.statics(Cache, 'int')</c>), and the class's static members, reached on it,
/// keep their state on it: a static's getter and setter, its type initializer and a static method read
/// <c>this</c>, which is the closed type they were reached through.
/// <para>
/// A static generic class, and an interface, whose module holds its statics alone (<see cref="InterfaceStatics"/>).
/// A generic class that is not static keeps its statics on the class, where an instance member reads them with no
/// closed type in hand.
/// </para>
/// </summary>
internal static class ClosedStatics
{
    /// <summary>Whether <paramref name="type"/> is a static generic class, or a generic interface, whose statics the
    /// build writes, so they are kept per closed type: one of type parameters of its own, declared in no generic type, whose
    /// closed type its own type arguments name. Roslyn calls a class nested in a generic type generic too, with
    /// none of its own.</summary>
    internal static bool KeepsPerClosure(this INamedTypeSymbol? type) =>
        type is { Arity: > 0 }
        && type.ContainingType is not { IsGenericType: true }
        && (type is { IsStatic: true, TypeKind: TypeKind.Class }
            ? type.OriginalDefinition.Locations.Any(location => location.IsInSource) || type.IsRuntimeProvided()
            : InterfaceStatics.AreWritten(type));

    /// <summary>Whether the declaration <paramref name="type"/> is a static generic class or a generic interface, read from its syntax
    /// where its twin is written, by the rule <see cref="KeepsPerClosure(INamedTypeSymbol?)"/> reads its symbol.</summary>
    internal static bool KeepsPerClosure(TypeDeclarationSyntax type) =>
        type.TypeParameterList is { Parameters.Count: > 0 }
        && (type is InterfaceDeclarationSyntax
            || type is ClassDeclarationSyntax && type.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword))
        && !type.Ancestors().OfType<TypeDeclarationSyntax>().Any(owner => owner.TypeParameterList is { Parameters.Count: > 0 });

    /// <summary>The receiver its static members read: <c>this</c>, the closed type they were reached through.</summary>
    internal const string Own = "this";

    /// <summary>
    /// The receiver of <paramref name="member"/>, a static of <paramref name="declaring"/> written at <paramref name="at"/>,
    /// or null for one that is its class's own. Inside the class's own code, through its own type parameters, it
    /// is <c>this</c>. Through a closed type it is that closure's statics. Through a type argument known only at
    /// run time (<c>Cache&lt;U&gt;</c> in generic code), which no text names, it is refused (EQ2018).
    /// <para>
    /// A CONSTANT is one value for every closed type, so it is its class's own wherever it is read: a default member of a
    /// generic interface, copied into the class that takes it, read <c>this.max</c> off an instance that has none (#2655).
    /// </para>
    /// </summary>
    internal static JsExpr? Home(INamedTypeSymbol? declaring, ISymbol? member, SyntaxNode at, ConversionContext context)
    {
        if (member is IFieldSymbol { IsConst: true } || !declaring.KeepsPerClosure()) return null;
        var definition = declaring!.OriginalDefinition;
        if (SymbolEqualityComparer.Default.Equals(declaring, definition) && WrittenIn(definition, at, context))
            return JsExpr.Identifier(Own);
        // Imported as any reference to the class is, from the runtime where the runtime provides it.
        var twin = definition.Locations.Any(location => location.IsInSource)
            ? definition.IntroduceTwin(context)
            : Registered(definition, context);
        if (ObjectCreationStrategy.ArgumentsOf(declaring) is { } closure)
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.Statics), JsExpr.Identifier(twin), JsExpr.Literal(JsStringLiteral.Quote(closure)));
        }
        context.Report(context.SemanticHelper.Original(at), ConversionSeverity.Error, "EQ2018",
            $"'{declaring.ToDisplayString()}' is a "
            + (declaring.TypeKind == TypeKind.Interface ? "generic interface" : "static generic class")
            + " reached through a type argument known only at run time. C# keeps one set of statics per closed type, and the browser carries no type arguments at run time, "
            + "so nothing can say which closed type's statics this is. Reach it through a closed type "
            + $"('{definition.Name}<int>'), or pass in what it holds.");
        return JsExpr.Identifier(twin);
    }

    /// <summary>The twin of a class read from metadata, registered for its module's import.</summary>
    private static string Registered(INamedTypeSymbol definition, ConversionContext context)
    {
        definition.RegisterIntroduced(context);
        return definition.TwinReference();
    }

    /// <summary>Whether <paramref name="at"/> is code of <paramref name="definition"/>'s own declarations, not of a
    /// type declared inside them, whose code runs with no closed type of the outer one in hand.</summary>
    private static bool WrittenIn(INamedTypeSymbol definition, SyntaxNode at, ConversionContext context)
    {
        var written = context.SemanticHelper.Original(at);
        if (written.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } enclosing) return false;
        return definition.ReadDeclarations().Any(reference =>
            reference.SyntaxTree == enclosing.SyntaxTree && reference.Span == enclosing.Span);
    }
}
