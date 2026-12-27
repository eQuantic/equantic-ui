using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether running a piece of the app's C# may write what something else reads, so a lowering may read a member again after
/// it, or must have kept what it read before (<see cref="MatchParts"/>).
/// <para>
/// It is a list of what is known to write nothing: what names storage or computes from values, a call whose body the build
/// sees and which holds nothing else, and a call of a value .NET never changes (a string, a number, a date). Anything it
/// does not know may write, a member an override or an implementation answers for among them, since the class that answers
/// may be compiled after this one. A local is the piece's own, and writing one changes nothing another reads.
/// </para>
/// </summary>
internal static class Effects
{
    /// <summary>Whether running <paramref name="run"/> may write.</summary>
    public static bool MayWrite(IOperation run, Compilation compilation) => MayWrite(run, compilation, Seen());

    /// <summary>Whether calling <paramref name="method"/>, an accessor among them, may write. Nothing called writes nothing.</summary>
    public static bool MayWrite(IMethodSymbol? method, Compilation compilation) => MayWrite(method, compilation, Seen());

    private static HashSet<ISymbol> Seen() => new(SymbolEqualityComparer.Default);

    private static bool MayWrite(IOperation run, Compilation compilation, HashSet<ISymbol> seen)
    {
        return run.DescendantsAndSelf().Any(operation => operation switch
        {
            IPropertyReferenceOperation read => Runs(read.Property),
            IImplicitIndexerReferenceOperation read => Runs(read.IndexerSymbol) || Runs(read.LengthSymbol),
            IInvocationOperation call => Runs(call.TargetMethod),
            IMethodReferenceOperation group => Runs(group.Method),
            IObjectCreationOperation made => !IsNeverChanged(made.Type),
            IConversionOperation conversion => Runs(conversion.OperatorMethod),
            IUnaryOperation unary => Runs(unary.OperatorMethod),
            IBinaryOperation binary => Runs(binary.OperatorMethod)
                || binary.Type?.SpecialType == SpecialType.System_String && !(IsWrittenAsText(binary.LeftOperand) && IsWrittenAsText(binary.RightOperand)),
            IInterpolationOperation hole => !IsWrittenAsText(hole.Expression),
            IDeconstructionAssignmentOperation => true,
            ICompoundAssignmentOperation step => Runs(step.OperatorMethod) || !IsItsOwn(step.Target),
            IAssignmentOperation write => !IsItsOwn(write.Target),
            IIncrementOrDecrementOperation step => Runs(step.OperatorMethod) || !IsItsOwn(step.Target),
            // What is handed by ref is written by the body that takes it, which is asked for itself.
            IArgumentOperation argument => argument.Parameter is { RefKind: RefKind.Out } && !IsItsOwn(argument.Value),
            IRecursivePatternOperation asked => Runs(asked.DeconstructSymbol),
            IListPatternOperation asked => Runs(asked.LengthSymbol) || Runs(asked.IndexerSymbol),
            ISlicePatternOperation asked => Runs(asked.SliceSymbol),
            _ => !WritesNothing(operation),
        });

        bool Runs(ISymbol? member) => (member is IPropertySymbol property ? property.GetMethod : member) is IMethodSymbol method && MayWrite(method, compilation, seen);
    }

    private static bool MayWrite(IMethodSymbol? method, Compilation compilation, HashSet<ISymbol> seen)
    {
        if (method is null || !seen.Add(method.OriginalDefinition)) return false;
        var read = method.AssociatedSymbol as IPropertySymbol;
        if (read is not null && PropertyStore.IsHeldByTheObject(read)) return false;
        if (IsAnsweredElsewhere(method)) return true;
        // A record's own Deconstruct reads the members its parts are named for.
        if (method is { IsImplicitlyDeclared: true, Name: WellKnownMemberNames.DeconstructMethodName, ContainingType: { IsRecord: true } record })
            return method.Parameters.SelectMany(part => record.GetMembers(part.Name)).OfType<IPropertySymbol>().Any(part => MayWrite(part.GetMethod, compilation, seen));
        var bodies = method.ReadDeclarations();
        // One of an assembly that is only referenced: a property of its own, or a method of a value nothing changes.
        if (bodies.IsEmpty) return read is null && !IsNeverChanged(method.ContainingType);
        return bodies.Select(reference => reference.GetSyntax()).Any(syntax => syntax is not AccessorDeclarationSyntax { Body: null, ExpressionBody: null }
            && (compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax) is not { } body || MayWrite(body, compilation, seen)));
    }

    /// <summary>Whether a class derived from the one that declares <paramref name="method"/>, or one that implements it, may
    /// answer the call.</summary>
    private static bool IsAnsweredElsewhere(IMethodSymbol method) => method.IsAbstract
        || (method.IsVirtual || method.IsOverride && !method.IsSealed) && !method.ContainingType.IsSealed && !method.ContainingType.IsValueType;

    /// <summary>What names storage, chooses, declares, or holds other operations, each of which is asked for itself.</summary>
    private static bool WritesNothing(IOperation operation) => operation is
        ILiteralOperation or ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or IFieldReferenceOperation
        or IArrayElementReferenceOperation or IDiscardOperation or IDeclarationExpressionOperation or IDefaultValueOperation or INameOfOperation
        or ITypeOfOperation or IConditionalOperation or ICoalesceOperation or IConditionalAccessOperation or IConditionalAccessInstanceOperation
        or IIsTypeOperation or IIsPatternOperation or IPatternOperation or IPropertySubpatternOperation or ISwitchExpressionOperation
        or ISwitchExpressionArmOperation or ITupleOperation or IInterpolatedStringOperation or IInterpolatedStringTextOperation
        or IArrayCreationOperation or IArrayInitializerOperation or IDelegateCreationOperation or IAnonymousFunctionOperation
        or IMethodBodyOperation or ILocalFunctionOperation or IBlockOperation or IReturnOperation or IExpressionStatementOperation or IVariableInitializerOperation
        or IVariableDeclarationGroupOperation or IVariableDeclarationOperation or IVariableDeclaratorOperation;

    /// <summary>Whether <paramref name="target"/> is a variable only the piece names: a local, or a parameter it was handed by
    /// value or answers through. A parameter of a type's own list is a field of the object where a member names it.</summary>
    private static bool IsItsOwn(IOperation target) => target switch
    {
        ILocalReferenceOperation { Local.RefKind: RefKind.None } or IDeclarationExpressionOperation or IDiscardOperation => true,
        IParameterReferenceOperation { Parameter: { RefKind: RefKind.None or RefKind.Out } parameter } => !parameter.IsPrimaryConstructorParameter(),
        _ => false,
    };

    /// <summary>Whether a value goes into a text without a <c>ToString</c> of the app's.</summary>
    private static bool IsWrittenAsText(IOperation value)
    {
        while (value is IConversionOperation { IsImplicit: true } conversion) value = conversion.Operand;
        return (value.Type.UnwrapNullable() ?? value.Type) is { } type && (type.TypeKind == TypeKind.Enum || IsNeverChanged(type));
    }

    /// <summary>Whether <paramref name="type"/> is a value of .NET's that nothing changes, or a class of functions over them.</summary>
    private static bool IsNeverChanged(ITypeSymbol? type) => type is not null
        && (type.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_String or SpecialType.System_DateTime
            || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            || KeyValuePairStrategy.IsPair(type) || type.IsNamed("System.Math") || type.IsNamed("System.MathF") || type.IsNamed("System.Guid") || type.IsNamed("System.TimeSpan")
            || type.IsNamed("System.DateOnly") || type.IsNamed("System.TimeOnly") || type.IsNamed("System.DateTimeOffset"));
}
