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
    /// <summary>
    /// Whether <paramref name="type"/> is a static generic class, or a generic interface, whose statics the build writes,
    /// so they are kept per closed type. An interface declared in a generic type is generic too, as Roslyn says and as C#
    /// keeps its statics: <c>Outer&lt;int&gt;.IIn.Count</c> and <c>Outer&lt;string&gt;.IIn.Count</c> are two fields. A static class
    /// is one of type parameters of its own, declared in no generic type.
    /// </summary>
    internal static bool KeepsPerClosure(this INamedTypeSymbol? type) => type switch
    {
        { TypeKind: TypeKind.Interface, IsGenericType: true } => InterfaceStatics.AreWritten(type),
        { TypeKind: TypeKind.Class, IsStatic: true, Arity: > 0, ContainingType: not { IsGenericType: true } } =>
            type.OriginalDefinition.Locations.Any(location => location.IsInSource) || type.IsRuntimeProvided(),
        _ => false,
    };

    /// <summary>Whether the declaration <paramref name="type"/> is a static generic class or a generic interface, read from its syntax
    /// where its twin is written, by the rule <see cref="KeepsPerClosure(INamedTypeSymbol?)"/> reads its symbol.</summary>
    internal static bool KeepsPerClosure(TypeDeclarationSyntax type, SemanticModel? model) => type switch
    {
        InterfaceDeclarationSyntax => ParametersOf(type).Any(),
        ClassDeclarationSyntax => type.TypeParameterList is { Parameters.Count: > 0 }
            && type.Says(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword, model)
            && !type.Ancestors().OfType<TypeDeclarationSyntax>().Any(owner => owner.TypeParameterList is { Parameters.Count: > 0 }),
        _ => false,
    };

    /// <summary>The type parameters the code of <paramref name="type"/> can name: its own, and those of the types it is
    /// declared in.</summary>
    internal static IEnumerable<TypeParameterSyntax> ParametersOf(TypeDeclarationSyntax type) =>
        type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>()
            .SelectMany(owner => owner.TypeParameterList?.Parameters.ToArray() ?? []);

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
        if (ClosureOf(declaring) is { } closure)
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.Statics), JsExpr.Identifier(twin), JsExpr.Literal(JsStringLiteral.Quote(closure)));
        }
        context.Report(context.SemanticHelper.Original(at), ConversionSeverity.Error, "EQ2018",
            $"'{declaring.ToDisplayString()}' is a "
            + (declaring.TypeKind == TypeKind.Interface ? "generic interface" : "static generic class")
            + " reached through a type argument known only at run time. C# keeps one set of statics per closed type, and the browser carries no type arguments at run time, "
            + "so nothing can say which closed type's statics this is. Reach it through a closed type "
            + $"('{ClosedName(definition)}'), or pass in what it holds.");
        return JsExpr.Identifier(twin);
    }

    /// <summary>
    /// Refuses <paramref name="member"/>, reached through a type parameter at <paramref name="at"/>, and says whether it
    /// did (EQ2018). A type parameter reaches a <c>static abstract</c> or a <c>static virtual</c> member, and C# runs the
    /// one of the type its argument is: <c>T.Zero</c>, or <c>a + b</c> over two values of <c>T</c>. The browser carries no
    /// type arguments at run time, so nothing says whose it is: <c>T.zero</c> went out as written, and threw where it ran.
    /// </summary>
    internal static bool RefusedThrough(ISymbol? member, SyntaxNode at, ConversionContext context)
    {
        if (member is not { IsStatic: true, ContainingType.TypeKind: TypeKind.Interface } || !(member.IsAbstract || member.IsVirtual))
            return false;
        context.Report(context.SemanticHelper.Original(at), ConversionSeverity.Error, "EQ2018",
            $"'{member.ToDisplayString()}' is a static member reached through a type parameter. C# runs the one of the type "
            + "the type argument is, and the browser carries no type arguments at run time, so nothing can say whose it is. "
            + (member is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator or MethodKind.Conversion }
                ? "Write the method for the type it computes with, or take the operation as a parameter, a Func the caller writes."
                : "Reach it on the type that declares it, or pass in what it answers."));
        return true;
    }

    /// <summary>The type arguments <paramref name="type"/> is closed over, those of the types it is declared in first, or
    /// null where one is a type parameter.</summary>
    private static string? ClosureOf(INamedTypeSymbol type)
    {
        var closure = new List<string>();
        for (var owner = type; owner is not null; owner = owner.ContainingType)
        {
            if (owner.Arity == 0) continue;
            if (ObjectCreationStrategy.ArgumentsOf(owner) is not { } arguments) return null;
            closure.Insert(0, arguments);
        }
        return string.Join(", ", closure);
    }

    /// <summary><paramref name="definition"/> as C# names a closed type of it, <c>Outer&lt;int&gt;.IIn</c>.</summary>
    private static string ClosedName(INamedTypeSymbol definition)
    {
        var name = definition.Arity == 0 ? definition.Name
            : $"{definition.Name}<{string.Join(", ", Enumerable.Repeat("int", definition.Arity))}>";
        return definition.ContainingType is { IsGenericType: true } owner ? $"{ClosedName(owner)}.{name}" : name;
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
