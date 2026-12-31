using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary><c>foreach (var x in xs)</c> → <c>for (const x of xs)</c>; <c>await foreach</c> →
/// <c>for await</c>. A dictionary is iterable as it is, its runtime class enumerating its pairs, and a
/// <c>List&lt;T&gt;</c> is walked through its version (<see cref="Walked"/>).</summary>
public class ForEachStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is ForEachStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var foreachStmt = (ForEachStatementSyntax)node;
        var item = foreachStmt.Identifier.ValueText.ToJsIdentifier();
        var declared = ExpressionVariableScanner.Declarations(foreachStmt.Expression, context);
        // A string enumerates its chars, the UTF-16 code units, where JavaScript's iterator gives code
        // points: `foreach (var c in "a😀b")` counted three where .NET counts four (#524). A type that
        // may hold one (`object`, `IEnumerable`, `IEnumerable<char>`) asks the value what it is.
        var source = context.Converter.ConvertIr(foreachStmt.Expression);
        var sourceType = context.SemanticHelper.GetType(foreachStmt.Expression);
        IterableTwin.FenceForEach(foreachStmt, sourceType, context);
        // A class's public GetEnumerator() beside the interface's, which C#'s foreach binds and its
        // iteration does not, is called as the loop binds it (IterableTwin.ForEachSource).
        var bound = foreachStmt.AwaitKeyword.Value == null && context.SemanticHelper.ForEachInfo(foreachStmt) is { } info
            ? IterableTwin.ForEachSource(info, sourceType, source, context.UsedHelpers)
            : null;
        var collection = JsExprWriter.Write(sourceType switch
        {
            _ when bound is not null => bound,
            { SpecialType: SpecialType.System_String } => JsExpr.Call(JsExpr.Member(source, "split"), JsExpr.Literal("''")),
            _ when MayHoldAString(sourceType) => Enumerable(source, sourceType!, context),
            // `IList`, `ICollection` and `Array` hold no text, and hand over each element as an `object` too.
            _ when Boxing.SaysNoItem(sourceType) => Walked(Enumerable(source, sourceType!, context), sourceType, context),
            _ => Walked(source, sourceType, context),
        });

        var body = context.Converter.ConvertStatementIr(foreachStmt.Statement);
        var loopType = foreachStmt.AwaitKeyword.Value != null ? "for await" : "for";

        // The ELEMENT converts to the loop variable's type, one item at a time — `foreach (long l
        // in ints)` makes each int a BigInt, `foreach (int code in chars)` each char its code unit,
        // `foreach (Money m in ints)` calls the type's conversion. The syntax shows none of it; the
        // bound tree reports the conversion (ForEachStatementInfo), and ValueFlow's table applies
        // it. A conversion that changes nothing on this side keeps the plain loop.
        var keyword = ValueCopies.DeclaredAs([context.SemanticHelper.GetDeclaredSymbol(foreachStmt)], foreachStmt.Statement, context);
        JsStatement loop;
        if (ElementConversion(foreachStmt, item, context) is { } converted)
        {
            var statements = new List<JsStatement> { keyword == "let" ? JsStatement.Let(item, "", converted) : JsStatement.Const(item, converted) };
            statements.AddRange(body is JsBlock block ? block.Statements : new[] { body });
            loop = JsStatement.Headed($"{loopType} (const ${item} of {collection})", JsStatement.Block(statements));
        }
        else
        {
            loop = JsStatement.Headed($"{loopType} ({keyword} {item} of {collection})", body);
        }

        // What the collection expression declares (`foreach (var c in Parse(s, out var n) …)`) is
        // the loop's own: Roslyn scopes it to the statement, so two sibling loops may repeat a name,
        // and a block around the loop is where it is declared. The collection is read once, so one
        // variable per loop is .NET's answer too.
        return declared.Length == 0 ? loop : JsStatement.Block([JsStatement.Raw(declared.TrimEnd()), loop]);
    }

    /// <summary>
    /// What a loop walks: a <c>List&lt;T&gt;</c> through the runtime's <c>listWalk</c>, which compares the
    /// list's version at every step and refuses a change, as .NET's enumerator does (#863), where the
    /// array's own iterator walked on over what the body added. A sequence held as an interface a list
    /// answers to, or as a class derived from a list, may be one: <c>sequenceWalk</c> walks a list through its
    /// version and anything else as it is, since .NET's list enumerator refuses the change through every face.
    /// Anything else is walked as it is.
    /// </summary>
    internal static JsExpr Walked(JsExpr source, ITypeSymbol? sourceType, ConversionContext context)
    {
        if (sourceType?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>")
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.ListWalk), source);
        }
        if (!MayHoldAList(sourceType)) return source;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.SequenceWalk), source);
    }

    /// <summary>The faces a <c>List&lt;T&gt;</c> answers to, and a class derived from one.</summary>
    private static bool MayHoldAList(ITypeSymbol? type)
    {
        if (type is null) return false;
        if (type.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.IEnumerable<T>"
            or "System.Collections.Generic.ICollection<T>" or "System.Collections.Generic.IList<T>"
            or "System.Collections.Generic.IReadOnlyCollection<T>" or "System.Collections.Generic.IReadOnlyList<T>"
            or "System.Collections.IEnumerable" or "System.Collections.ICollection" or "System.Collections.IList")
            return true;
        for (var at = type.BaseType; at is not null; at = at.BaseType)
            if (at.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return true;
        return false;
    }

    private static JsExpr? ElementConversion(ForEachStatementSyntax foreachStmt, string item, ConversionContext context)
    {
        if (context.SemanticHelper.ForEachInfo(foreachStmt) is not { } info) return null;
        var conversion = info.ElementConversion;
        if (!conversion.Exists) return null;
        if (context.SemanticHelper.GetDeclaredSymbol(foreachStmt) is not ILocalSymbol variable) return null;
        // An object and a dynamic are one type to C#, whose conversion is an identity, and are held apart here (Boxing.IntoADynamic).
        if (conversion.IsIdentity && variable.Type.TypeKind != TypeKind.Dynamic) return null;

        var element = JsExpr.Identifier("$" + item);
        var applied = context.ConvertingAt(foreachStmt.Type,
            () => ValueFlow.Apply(conversion, info.ElementType, variable.Type, null, null, element, context));
        return JsExprWriter.Write(applied) == "$" + item ? null : applied;
    }

    /// <summary>Whether a value of this static type may be a string: <c>object</c>, <c>dynamic</c>,
    /// the non-generic <c>IEnumerable</c>, and <c>IEnumerable&lt;char&gt;</c>.</summary>
    private static bool MayHoldAString(ITypeSymbol? type) => type switch
    {
        { SpecialType: SpecialType.System_Object or SpecialType.System_Collections_IEnumerable } => true,
        { TypeKind: TypeKind.Dynamic } => true,
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } sequence =>
            sequence.TypeArguments[0].SpecialType == SpecialType.System_Char,
        _ => false,
    };

    /// <summary>The walk of such a value. Its element is an <c>object</c> where the type names no other, so a char of a text
    /// is boxed as <c>IEnumerator.Current</c> boxes it, and so is an element of a sequence that went into the face holding what is
    /// boxed (<see cref="Boxing.ItemNoLongerSaid"/>, #3169). A <c>dynamic</c> boxes nothing here, so its elements are as they are held.</summary>
    internal static JsExpr Enumerable(JsExpr source, ITypeSymbol sourceType, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var walk = JsExpr.Identifier(Eq.LinqEnumerable);
        return sourceType is INamedTypeSymbol { IsGenericType: true } or { TypeKind: TypeKind.Dynamic }
            ? JsExpr.Call(walk, source)
            : JsExpr.Call(walk, source, JsExpr.Literal("true"));
    }

    public int Priority => 0;
}
