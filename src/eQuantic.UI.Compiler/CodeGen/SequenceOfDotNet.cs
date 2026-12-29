using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether .NET's own code, or the compiler's, made a sequence, so that walking it runs no enumerator the app wrote whatever interface
/// it is typed as: what a method of LINQ answers, a query, an iterator, a collection expression, and a list or an array handed as an
/// <c>IEnumerable&lt;T&gt;</c>. A fence that asked the interface alone refused <c>string.Join(",", list.Where(…))</c> wherever a type of the
/// app's took <c>IEnumerable&lt;int&gt;</c> and kept its own <c>GetEnumerator</c> on the server (#3278). A sequence such a method was made over is
/// asked where the method is handed it. A query is what its last clause calls, which may be a method of the app's own, and what a
/// Server Action answers is an array, whatever it is declared to.
/// </summary>
internal static class SequenceOfDotNet
{
    /// <summary>The same of a sequence as it is <paramref name="written"/>: C# gives an operation to what stands in parentheses or
    /// under a <c>!</c>, and none to those.</summary>
    internal static bool Is(ExpressionSyntax written, ConversionContext context) => written switch
    {
        ParenthesizedExpressionSyntax held => Is(held.Expression, context),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure => Is(sure.Operand, context),
        _ => context.SemanticHelper.GetOperation(written) is { } value && Is(value),
    };

    internal static bool Is(IOperation sequence)
    {
        var value = UnnamedCalls.Given(sequence);
        return value.Type is IArrayTypeSymbol
            || value.Type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: not SpecialType.System_Object } own && !IsInSource(own)
            || value switch
            {
                ITranslatedQueryOperation query => Is(query.Operation),
                ICollectionExpressionOperation { Type.TypeKind: TypeKind.Interface } => true,
                IThrowOperation => true,
                IAwaitOperation { Operation: IInvocationOperation { TargetMethod: var action } } => ServerActionMark.IsOn(action),
                IConversionOperation { OperatorMethod: null } cast => Is(cast.Operand),
                IConditionalOperation { WhenFalse: { } otherwise } either => Is(either.WhenTrue) && Is(otherwise),
                ICoalesceOperation either => Is(either.Value) && Is(either.WhenNull),
                ISwitchExpressionOperation choice => choice.Arms.All(arm => Is(arm.Value)),
                IConditionalAccessOperation access => Is(access.WhenNotNull),
                ISimpleAssignmentOperation assigned => Is(assigned.Value),
                IInvocationOperation call => IsAnsweredBy(call),
                IPropertyReferenceOperation { Property: var property } => !IsInSource(property) && property.OriginalDefinition.Type.TypeKind == TypeKind.Interface,
                _ => false,
            };
    }

    /// <summary>A method of .NET's declared to answer a sequence makes one, except those that hand back the one they are given. One that
    /// answers a <c>T</c> hands on what the app put there. A method of the app's makes one where its body is an iterator's.</summary>
    private static bool IsAnsweredBy(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (IsInSource(method)) return method is { IsIterator: true, IsVirtual: false, IsOverride: false };
        return UnnamedCalls.HandsItsSourceOn(method)
            ? (call.Instance ?? call.Arguments.FirstOrDefault()?.Value) is { } source && Is(source)
            : method.OriginalDefinition.ReturnType.TypeKind == TypeKind.Interface;
    }

    private static bool IsInSource(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);
}
