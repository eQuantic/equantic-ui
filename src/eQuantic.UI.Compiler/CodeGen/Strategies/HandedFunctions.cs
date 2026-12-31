using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The functions generic code is handed beside its values, and what it does only where it was handed none (#3365):
/// <c>label is null ? $"{value}" : label(value)</c> writes the value as text where no <c>Func&lt;T, string&gt;</c> came with it. The code
/// that closes the parameter hands the function or leaves it out, so what stands for it is asked there.
/// <para>
/// The functions a code was handed are told by the names of its parameters, and by those of the members an initializer gives, in one text,
/// since what the code does is read once for each of them.
/// </para>
/// </summary>
internal static class HandedFunctions
{
    /// <summary>Where what stands for a function runs: wherever it is written, where the object that would hold the function has none, or
    /// nowhere, since the function was handed.</summary>
    internal enum Runs { WhereItIs, WhereItsObjectIsMade, Nowhere }

    /// <summary>The functions <paramref name="use"/>, a call or a construction, hands to the code it uses.</summary>
    /// <param name="use">The use.</param>
    /// <param name="own">The functions the code around the use was handed itself.</param>
    /// <param name="around">That code, where it is generic: a member hands on what its object holds, which was asked where the object is made.</param>
    /// <param name="compilation">The app's compilation.</param>
    internal static string At(IOperation? use, string own, ISymbol? around = null, Compilation? compilation = null)
    {
        return use switch
        {
            IInvocationOperation { TargetMethod: { MethodKind: MethodKind.LocalFunction } inside } call => Named([.. By(call.Arguments, IsHere),
                // A local function reads the parameters of the code around it.
                .. own.Split(',').Except(inside.Parameters.Select(parameter => parameter.Name))]),
            IInvocationOperation call => Named(By(call.Arguments, IsHere)),
            IObjectCreationOperation made => Named(By(made.Arguments, IsHere).Concat((made.Initializer?.Initializers ?? []).OfType<ISimpleAssignmentOperation>()
                .Where(given => given.Target is IMemberReferenceOperation && IsHere(given.Value)).Select(given => ((IMemberReferenceOperation)given.Target).Member.Name))),
            _ => "",
        };

        bool IsHere(IOperation value) => IsHanded(value, own)
            || around is not null && compilation is not null && HeldByTheObject(value) is { } function && (around is not INamedTypeSymbol || IsAmong(function, around, own, compilation));
    }

    /// <summary>Whether <paramref name="use"/> hands on a function its object holds, so that what is done without one is done or not by how the
    /// object was made.</summary>
    internal static bool HandsOnTheObjects(IOperation? use) => use is IInvocationOperation or IObjectCreationOperation
        && (use is IInvocationOperation call ? call.Arguments : ((IObjectCreationOperation)use).Arguments).Any(argument => HeldByTheObject(argument.Value) is not null);

    private static ISymbol? HeldByTheObject(IOperation value) => FunctionOf(value).FirstOrDefault(IsHandedToTheObject);

    /// <summary>The functions a type hands to its base, by each of its constructors, where the type was handed <paramref name="own"/>.</summary>
    internal static string ToTheBase(INamedTypeSymbol type, string own, Compilation compilation)
    {
        IEnumerable<string>? handed = null;
        foreach (var declaration in type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>())
        {
            var calls = declaration.Members.OfType<ConstructorDeclarationSyntax>().Select(constructor => (SyntaxNode?)constructor.Initializer)
                .Concat(declaration.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>() ?? []).OfType<SyntaxNode>().ToList();
            if (calls.Count == 0 || compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
            foreach (var call in calls.Select(call => model.GetOperation(call)).OfType<IInvocationOperation>()
                         .Where(call => !SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType.OriginalDefinition, type.OriginalDefinition)))
                handed = handed is null ? By(call.Arguments, value => IsHanded(value, own)) : handed.Intersect(By(call.Arguments, value => IsHanded(value, own)));
        }

        return Named(handed ?? []);
    }

    /// <summary>Where what the code does at <paramref name="at"/> runs, for a code handed <paramref name="functions"/>.</summary>
    internal static Runs Where(IOperation at, ISymbol code, string functions, Compilation compilation)
    {
        var runs = Runs.WhereItIs;
        foreach (var function in NoneAt(at))
        {
            if (IsHandedToTheObject(function))
            {
                // A member is named with nothing said of the object it is called on, which was handed the function or not where it was made.
                if (code is not INamedTypeSymbol) return Runs.Nowhere;
                runs = Runs.WhereItsObjectIsMade;
            }
            if (IsAmong(function, code, functions, compilation)) return Runs.Nowhere;
        }

        return runs;
    }

    private static string Named(IEnumerable<string> functions) =>
        string.Join(',', functions.Where(name => name.Length > 0).Distinct().Order(StringComparer.Ordinal));

    private static IEnumerable<string> By(IEnumerable<IArgumentOperation> arguments, Func<IOperation, bool> isHanded) => arguments
        .Where(argument => argument is { ArgumentKind: ArgumentKind.Explicit, Parameter: not null } && isHanded(argument.Value))
        .Select(argument => argument.Parameter!.Name);

    /// <summary>Whether a value is a function, and none that may be null as far as C# can say.</summary>
    private static bool IsHanded(IOperation value, string own)
    {
        value = Bare(value);
        if (value is IDelegateCreationOperation) return true;
        return value.Type?.TypeKind == TypeKind.Delegate && value is not (IDefaultValueOperation or { ConstantValue.HasValue: true })
            && (value is IParameterReferenceOperation { Parameter: var parameter } && own.Split(',').Contains(parameter.Name)
                || value.SemanticModel?.GetTypeInfo(value.Syntax).Nullability.FlowState != NullableFlowState.MaybeNull);
    }

    private static IOperation Bare(IOperation value)
    {
        while (true)
            switch (value)
            {
                case IParenthesizedOperation around: value = around.Operand; break;
                case IConversionOperation { OperatorMethod: null } converted: value = converted.Operand; break;
                default: return value;
            }
    }

    private static bool IsHandedToTheObject(ISymbol function) => function is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } } or IFieldSymbol or IPropertySymbol;

    private static bool IsAmong(ISymbol function, ISymbol code, string functions, Compilation compilation)
    {
        if (functions.Length == 0) return false;
        if (function is IParameterSymbol { ContainingSymbol: var taker })
            return functions.Split(',').Contains(function.Name) && (code is INamedTypeSymbol ? IsHandedToTheObject(function) : IsIn(taker));
        return functions.Split(',').Contains(function.Name) || HandedByGenericCode.ToTheMember(function, compilation).ToList() is { Count: > 0 } given
            && given.All(value => Bare(value) is IParameterReferenceOperation { Parameter: var parameter } && IsHandedToTheObject(parameter) && functions.Split(',').Contains(parameter.Name));

        bool IsIn(ISymbol around)
        {
            for (var at = code; at is not null; at = at.ContainingSymbol)
                if (SymbolEqualityComparer.Default.Equals(at, around.OriginalDefinition)) return true;
            return false;
        }
    }

    /// <summary>The functions that are null wherever <paramref name="at"/> runs, by what the code around it asks.</summary>
    private static IEnumerable<ISymbol> NoneAt(IOperation at)
    {
        for (; at.Parent is { } around; at = around)
            foreach (var function in around switch
                     {
                         IConditionalOperation choice when choice.WhenTrue == at => NoneWhere(choice.Condition, holds: true),
                         IConditionalOperation choice when choice.WhenFalse == at => NoneWhere(choice.Condition, holds: false),
                         ICoalesceOperation choice when choice.WhenNull == at => FunctionOf(choice.Value is IConditionalAccessOperation called && AnswersAText(called) ? called.Operation : choice.Value),
                         ICoalesceAssignmentOperation choice when choice.Value == at => FunctionOf(choice.Target),
                         IBlockOperation block => block.Operations.TakeWhile(before => before != at).OfType<IConditionalOperation>()
                             .Where(before => before.WhenFalse is null && Leaves(before.WhenTrue)).SelectMany(before => NoneWhere(before.Condition, holds: false)),
                         _ => Enumerable.Empty<ISymbol>(),
                     })
                yield return function;
    }

    /// <summary>The functions that are null where <paramref name="condition"/> answers <paramref name="holds"/>.</summary>
    private static IEnumerable<ISymbol> NoneWhere(IOperation condition, bool holds) => Bare(condition) switch
    {
        IUnaryOperation { OperatorKind: UnaryOperatorKind.Not } not => NoneWhere(not.Operand, !holds),
        IIsPatternOperation { Pattern: IConstantPatternOperation { Value: var constant } } asked when holds && IsNull(constant) => FunctionOf(asked.Value),
        IIsPatternOperation { Pattern: INegatedPatternOperation { Pattern: IConstantPatternOperation { Value: var constant } } } asked when !holds && IsNull(constant) => FunctionOf(asked.Value),
        IIsPatternOperation { Pattern: IRecursivePatternOperation { DeconstructionSubpatterns.IsEmpty: true, PropertySubpatterns.IsEmpty: true } or IDeclarationPatternOperation } asked when !holds =>
            FunctionOf(asked.Value),
        IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals } two when holds => Compared(two),
        IBinaryOperation { OperatorKind: BinaryOperatorKind.NotEquals } two when !holds => Compared(two),
        IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } both when holds => [.. NoneWhere(both.LeftOperand, true), .. NoneWhere(both.RightOperand, true)],
        IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalOr } either when !holds => [.. NoneWhere(either.LeftOperand, false), .. NoneWhere(either.RightOperand, false)],
        _ => [],
    };

    private static IEnumerable<ISymbol> Compared(IBinaryOperation two) =>
        IsNull(two.RightOperand) ? FunctionOf(two.LeftOperand) : IsNull(two.LeftOperand) ? FunctionOf(two.RightOperand) : [];

    private static bool IsNull(IOperation value) => Bare(value).ConstantValue is { HasValue: true, Value: null };

    private static IEnumerable<ISymbol> FunctionOf(IOperation value) => Bare(value) switch
    {
        IParameterReferenceOperation { Parameter: { Type.TypeKind: TypeKind.Delegate } parameter } => [parameter],
        IMemberReferenceOperation { Type.TypeKind: TypeKind.Delegate, Instance: IInstanceReferenceOperation, Member: IFieldSymbol or IPropertySymbol } read => [read.Member.OriginalDefinition],
        _ => [],
    };

    /// <summary>Whether <c>label?.Invoke(value)</c> is null only where the function is.</summary>
    private static bool AnswersAText(IConditionalAccessOperation access) =>
        access.WhenNotNull is IInvocationOperation { Instance: IConditionalAccessInstanceOperation, TargetMethod: { MethodKind: MethodKind.DelegateInvoke, ReturnType.NullableAnnotation: not NullableAnnotation.Annotated } };

    private static bool Leaves(IOperation statement) => statement switch
    {
        IReturnOperation or IBranchOperation or IThrowOperation or IExpressionStatementOperation { Operation: IThrowOperation } => true,
        IBlockOperation { Operations: [.., var last] } => Leaves(last),
        _ => false,
    };
}
