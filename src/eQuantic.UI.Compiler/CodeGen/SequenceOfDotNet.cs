using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether .NET's own code, or the compiler's, made a sequence, so that walking it runs no enumerator the app wrote whatever interface
/// it is typed as: what a method of LINQ answers, a query, an iterator, a collection expression, and a list or an array handed as an
/// <c>IEnumerable&lt;T&gt;</c>. A fence that asked the interface alone refused <c>string.Join(",", list.Where(…))</c> wherever a type of the
/// app's took <c>IEnumerable&lt;int&gt;</c> and kept its own <c>GetEnumerator</c> on the server (#3278). A sequence such a method was made over is
/// asked where the method is handed it. A query is what its last clause calls, which may be a method of the app's own, and what a
/// Server Action answers is an array, whatever it is declared to. What a property of the SDK's vocabulary answers is what the app put in
/// it, a <c>BoxStyle</c>'s shadows, and says no more of its value than a variable does.
/// </summary>
internal static class SequenceOfDotNet
{
    /// <summary>The interfaces of .NET's which a type of each solution takes, whose members may be that type's.</summary>
    private static readonly ConditionalWeakTable<Compilation, IReadOnlySet<string>> Taken = new();

    /// <summary>The same of a sequence as it is <paramref name="written"/>: C# gives an operation to what stands in parentheses or
    /// under a <c>!</c>, and none to those.</summary>
    internal static bool Is(ExpressionSyntax written, ConversionContext context) => written switch
    {
        ParenthesizedExpressionSyntax held => Is(held.Expression, context),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure => Is(sure.Operand, context),
        _ => context.SemanticHelper.GetOperation(written) is { } value && Is(value, context),
    };

    internal static bool Is(IOperation sequence, ConversionContext context)
    {
        var value = UnnamedCalls.Given(sequence);
        return value.Type is IArrayTypeSymbol
            || value.Type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: not SpecialType.System_Object } own && !IsInSource(own)
            || value switch
            {
                ITranslatedQueryOperation query => Is(query.Operation, context),
                ICollectionExpressionOperation { Type.TypeKind: TypeKind.Interface } => true,
                IThrowOperation => true,
                IAwaitOperation { Operation: IInvocationOperation { TargetMethod: var action } } => ServerActionMark.IsOn(action),
                IConversionOperation { OperatorMethod: null } cast => Is(cast.Operand, context),
                IConditionalOperation { WhenFalse: { } otherwise } either => Is(either.WhenTrue, context) && Is(otherwise, context),
                ICoalesceOperation either => Is(either.Value, context) && Is(either.WhenNull, context),
                ISwitchExpressionOperation choice => choice.Arms.All(arm => Is(arm.Value, context)),
                IConditionalAccessOperation access => Is(access.WhenNotNull, context),
                ISimpleAssignmentOperation assigned => Is(assigned.Value, context),
                IInvocationOperation call => IsAnsweredBy(call, context),
                IPropertyReferenceOperation { Property: var property } => IsOfDotNet(property, property.OriginalDefinition.Type, context),
                _ => false,
            };
    }

    /// <summary>A method of .NET's declared to answer a sequence makes one, except those that hand back the one they are given. One that
    /// answers a <c>T</c> hands on what the app put there. A method of the app's makes one where its body is an iterator's, and what an
    /// action answers with no <c>Task</c> is the array the call is waited for.</summary>
    private static bool IsAnsweredBy(IInvocationOperation call, ConversionContext context)
    {
        var method = call.TargetMethod;
        if (IsInSource(method)) return method is { IsIterator: true, IsVirtual: false, IsOverride: false } || SynchronousActions.Is(method);
        return UnnamedCalls.HandsItsSourceOn(method)
            ? (call.Instance ?? call.Arguments.FirstOrDefault()?.Value) is { } source && Is(source, context)
            : IsOfDotNet(method, method.OriginalDefinition.ReturnType, context);
    }

    /// <summary>Whether a member declared to answer a sequence is .NET's and runs no code of the app's: one of an interface does where a type of
    /// the solution takes that interface, an <c>IReadOnlyDictionary</c>'s <c>Values</c>.</summary>
    private static bool IsOfDotNet(ISymbol member, ITypeSymbol answered, ConversionContext context)
    {
        if (answered.TypeKind != TypeKind.Interface || !BoundaryShape.IsPlatform(member.ContainingType)) return false;
        return member.ContainingType.TypeKind != TypeKind.Interface
            || (context.ProjectCompilation ?? context.SemanticModel?.Compilation) is { } build && !Taken.GetValue(build, Read).Contains(KeyOf(member.ContainingType));
    }

    private static IReadOnlySet<string> Read(Compilation build) => build.ReferencedCompilations().Prepend(build)
        .SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin()).Where(type => type.TypeKind != TypeKind.Interface)
        .SelectMany(type => type.AllInterfaces).Where(BoundaryShape.IsPlatform).Select(KeyOf).ToHashSet(StringComparer.Ordinal);

    private static string KeyOf(INamedTypeSymbol type) => type.OriginalDefinition.ToDisplayString();

    private static bool IsInSource(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);
}
