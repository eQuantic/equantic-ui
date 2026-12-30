using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// <c>base.PrintMembers(builder)</c> where the base's is the one C# writes for a record and its twin holds none
/// (<see cref="OwnPrintMembers"/>, #3176): the base's members, written into the builder where the call is, and whether there
/// were any. A <c>PrintMembers</c> a twin holds is called as any other method is.
/// </summary>
public class PrintMembersStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }, ArgumentList.Arguments.Count: 1 } invocation
        && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol method
        && OwnPrintMembers.Is(method)
        && OwnPrintMembers.CalledBy(method.ContainingType) is null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var record = ((IMethodSymbol)context.SemanticHelper.GetSymbol(invocation)!).ContainingType;
        var builder = context.Converter.ConvertIr(invocation.ArgumentList.Arguments[0].Expression);
        var members = Printed(record).ToList();
        return members.Count == 0
            ? JsExpr.Template("({0}, false)", [builder])
            : JsExpr.Template("({0}.append({1}), true)", [builder, StringConversion.MembersText(JsExpr.Identifier("this"), members, context)]);
    }

    public int Priority => 20;

    /// <summary>What C# prints for a record: its base's members first, and then its own.</summary>
    private static IEnumerable<(string Name, ITypeSymbol? Type)> Printed(INamedTypeSymbol record) =>
        (record.BaseType is { IsRecord: true } parent ? Printed(parent) : []).Concat(RecordTypeEmitter.PrintedOwn(record));
}
