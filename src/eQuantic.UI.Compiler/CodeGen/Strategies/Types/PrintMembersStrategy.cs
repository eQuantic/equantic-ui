using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// <c>base.PrintMembers(builder)</c> where the base's is the one C# writes for a record and its twin holds none
/// (<see cref="OwnPrintMembers"/>, #3176): the base's members, written into the builder where the call is, and whether there
/// were any. Taken as a delegate it is the function that does so. A <c>PrintMembers</c> a twin holds is called, and handed, as
/// any other method is.
/// </summary>
public class PrintMembersStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }, ArgumentList.Arguments.Count: 1 }
            or MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax, Parent: not InvocationExpressionSyntax }
        && context.SemanticHelper.GetSymbol(node) is IMethodSymbol method
        && OwnPrintMembers.Is(method)
        && OwnPrintMembers.CalledBy(method.ContainingType) is null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var record = ((IMethodSymbol)context.SemanticHelper.GetSymbol(node)!).ContainingType;
        return node is InvocationExpressionSyntax invocation
            ? Into(context.Converter.ConvertIr(invocation.ArgumentList.Arguments[0].Expression), record, context)
            : JsExpr.Arrow(context.TypeAnnotations ? "$b: any" : "$b", Into(JsExpr.Identifier("$b"), record, context));
    }

    public int Priority => 20;

    /// <summary>The members of <paramref name="record"/> written into <paramref name="builder"/>, and whether there were any.</summary>
    private static JsExpr Into(JsExpr builder, INamedTypeSymbol record, ConversionContext context)
    {
        var members = Printed(record).ToList();
        return members.Count == 0
            ? JsExpr.Template("({0}, false)", [builder])
            : JsExpr.Template("({0}.append({1}), true)", [builder, StringConversion.MembersText(JsExpr.Identifier("this"), members, context)]);
    }

    /// <summary>What C# prints for a record: its base's members first, and then its own.</summary>
    private static IEnumerable<(string Name, ITypeSymbol? Type)> Printed(INamedTypeSymbol record) =>
        (record.BaseType is { IsRecord: true } parent ? Printed(parent) : []).Concat(RecordTypeEmitter.PrintedOwn(record));
}
