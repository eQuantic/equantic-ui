using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The delegate of a function written inside a member: a local function, a lambda, an anonymous method (#3361). C# compiles
/// one that captures no variable to a method of the class, over <c>this</c> where it reads the instance, so its delegate is
/// one for the object and the place it is written at, however many times the member runs. The browser makes the function
/// again at each run, so <c>-=</c> did not find a handler the run before had added, and it went on being called. Such a
/// function is written through <see cref="DelegateIdentity"/>, with the place for its signature.
/// <para>
/// One that captures a variable is a function of its own at each run in .NET too, over the variables that run holds, and is
/// written as it stands. So is one nothing can tell apart: a local function that is called and never handed on, or handed to
/// LINQ, which runs it and compares it with no other, and a lambda written where it is only run (<see cref="IsKept"/>).
/// </para>
/// </summary>
internal static class WrittenFunction
{
    private static readonly SourceAnswers<IParameterSymbol, bool> ToldApart = new(SymbolEqualityComparer.Default);

    /// <summary>The delegate of <paramref name="function"/>, a local function <paramref name="group"/> names, which the
    /// member holds as <paramref name="name"/>. The name alone where it is called.</summary>
    internal static JsExpr Handed(ExpressionSyntax group, IMethodSymbol function, string name, ConversionContext context)
    {
        var held = JsExpr.Identifier(name);
        if (group.Parent is InvocationExpressionSyntax call && call.Expression == group || IsRunByLinq(group, context)) return held;
        var declared = function.OriginalDefinition;
        if (Compiled(context) is not { } compilation || Declaration(declared, compilation) is not { } operation) return held;
        var arguments = function.TypeArguments.IsEmpty ? "" : $"<{string.Join(", ", function.TypeArguments.Select(argument => argument.ToDisplayString()))}>";
        return Shared(declared, operation, arguments, held, compilation, context);
    }

    /// <summary>The delegate of <paramref name="lambda"/>, which <paramref name="made"/> is.</summary>
    internal static JsExpr Kept(AnonymousFunctionExpressionSyntax lambda, JsExpr made, ConversionContext context) =>
        Compiled(context) is { } compilation && context.SemanticHelper.GetOperation(lambda) is IAnonymousFunctionOperation function
        && ReferenceEquals(function.Syntax, context.SemanticHelper.Original(lambda)) && IsKept(function, compilation)
            ? Shared(function.Symbol, function, "", made, compilation, context)
            : made;

    private static bool IsRunByLinq(ExpressionSyntax group, ConversionContext context) =>
        context.SemanticHelper.GetOperation(group)?.Parent is IDelegateCreationOperation { Parent: IArgumentOperation { Parameter: { } parameter } }
        && parameter.ContainingType.IsNamed("System.Linq.Enumerable");

    private static Compilation? Compiled(ConversionContext context) => context.ProjectCompilation ?? context.SemanticModel?.Compilation;

    private static JsExpr Shared(IMethodSymbol function, IOperation written, string arguments, JsExpr made, Compilation compilation,
        ConversionContext context)
    {
        var member = MemberOf(function);
        var captured = CapturedBy(function, written, member, compilation, new(SymbolEqualityComparer.Default));
        if (captured.HasFlag(Captured.Variable)) return made;
        var place = $"{member.ToDisplayString()}#{Ordinal(written.Syntax)}{arguments}";
        return captured.HasFlag(Captured.This)
            ? DelegateIdentity.Over(null, JsExpr.This, place, "", made, context)
            : DelegateIdentity.OfStatic(place, made, context);
    }

    /// <summary>What a function takes from around it.</summary>
    [Flags]
    private enum Captured { Nothing = 0, This = 1, Variable = 2 }

    /// <summary>
    /// What <paramref name="function"/> takes from around it, by itself or through a local function it names: the instance, or a
    /// variable of the member's or of a function it is written in. A parameter of the type's own list is the instance's where a
    /// member reads it, and the constructor's variable where an initializer does. A constant is no variable.
    /// </summary>
    private static Captured CapturedBy(IMethodSymbol function, IOperation written, ISymbol member, Compilation compilation, HashSet<ISymbol> seen)
    {
        if (!seen.Add(function)) return Captured.Nothing;
        var captured = Captured.Nothing;
        foreach (var operation in written.Descendants())
            captured |= operation switch
            {
                IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } => Captured.This,
                ILocalReferenceOperation { Local: { IsConst: false } local } when !IsIn(local, function) => Captured.Variable,
                IParameterReferenceOperation { Parameter: var parameter } when !IsIn(parameter, function) =>
                    parameter.IsPrimaryConstructorParameter() && member is IMethodSymbol
                    && !SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, member)
                        ? Captured.This
                        : Captured.Variable,
                IInvocationOperation { TargetMethod: { MethodKind: MethodKind.LocalFunction } called } => Through(called),
                IMethodReferenceOperation { Method: { MethodKind: MethodKind.LocalFunction } named } => Through(named),
                _ => Captured.Nothing,
            };
        return captured;

        // A local function inside this one is read with it. One nothing can read may take anything.
        Captured Through(IMethodSymbol other) =>
            IsIn(other.OriginalDefinition, function) ? Captured.Nothing
            : Declaration(other.OriginalDefinition, compilation) is { } declared
                ? CapturedBy(other.OriginalDefinition, declared, member, compilation, seen)
                : Captured.Variable;
    }

    /// <summary>Whether <paramref name="declared"/> is <paramref name="function"/>'s own, or of a function inside it.</summary>
    private static bool IsIn(ISymbol declared, IMethodSymbol function)
    {
        for (var around = declared.ContainingSymbol; around is IMethodSymbol; around = around.ContainingSymbol)
            if (SymbolEqualityComparer.Default.Equals(around, function)) return true;
        return false;
    }

    private static IOperation? Declaration(IMethodSymbol function, Compilation compilation) =>
        function.ReadDeclarations().Select(reference => reference.GetSyntax()).FirstOrDefault() is { } syntax
            ? compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax)
            : null;

    /// <summary>The member the function is written in: a method, an accessor, a constructor, or the field or the property whose
    /// initializer holds it.</summary>
    private static ISymbol MemberOf(IMethodSymbol function)
    {
        ISymbol member = function;
        while (member is IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.AnonymousFunction }) member = member.ContainingSymbol;
        return member;
    }

    /// <summary>Which of the functions its member writes this is, in the order they are written.</summary>
    private static int Ordinal(SyntaxNode function) => function.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault() is { } member
        ? member.DescendantNodes().Where(node => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
            .TakeWhile(node => node != function).Count()
        : 0;

    /// <summary>
    /// Whether <paramref name="function"/> goes where another run's may be compared to it: a variable that is handed on, a
    /// field, a property, the answer of a member, and a parameter that tells one delegate from another
    /// (<see cref="TellsApart(IParameterSymbol, Compilation)"/>). A lambda written as the argument of anything else is run, or kept by code that does not
    /// ask which one it is, and nothing is written for it.
    /// </summary>
    private static bool IsKept(IOperation function, Compilation compilation)
    {
        var value = function;
        while (value.Parent is IDelegateCreationOperation or IConversionOperation or IParenthesizedOperation or ICoalesceOperation
                   or ISwitchExpressionArmOperation
               || value.Parent is IConditionalOperation choice && choice.Condition != value
               || value.Parent is ISwitchExpressionOperation arms && arms.Value != value)
            value = value.Parent;
        return value.Parent switch
        {
            IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Symbol: var local } } => IsHandedOn(local, value),
            IAssignmentOperation { Target: ILocalReferenceOperation { Local: var local } } assigned and (ISimpleAssignmentOperation or ICoalesceAssignmentOperation)
                when assigned.Value == value => IsHandedOn(local, value),
            IAssignmentOperation { Target: not IDiscardOperation } assigned and (ISimpleAssignmentOperation or ICoalesceAssignmentOperation) => assigned.Value == value,
            IFieldInitializerOperation { InitializedFields: [{ IsStatic: false }, ..] } => true,
            IPropertyInitializerOperation { InitializedProperties: [{ IsStatic: false }, ..] } => true,
            IReturnOperation => true,
            IArgumentOperation { Parameter: { } parameter } => ToldApart.Of(parameter.OriginalDefinition, compilation, TellsApart),
            _ => false,
        };
    }

    /// <summary>Whether <paramref name="variable"/> is read for anything but to be called.</summary>
    private static bool IsHandedOn(ILocalSymbol variable, IOperation at)
    {
        while (at.Parent is { } outer) at = outer;
        return at.Descendants().OfType<ILocalReferenceOperation>().Any(read =>
            SymbolEqualityComparer.Default.Equals(read.Local, variable) && !IsCalled(read)
            && !(read.Parent is IAssignmentOperation { Target: var target } and not ICompoundAssignmentOperation && target == read));
    }

    private static bool IsCalled(IOperation read) =>
        read.Parent is IInvocationOperation { TargetMethod.MethodKind: MethodKind.DelegateInvoke, Instance: { } called } && called == read
        || read.Parent is IConditionalAccessOperation { WhenNotNull: IInvocationOperation { TargetMethod.MethodKind: MethodKind.DelegateInvoke, Instance: IConditionalAccessInstanceOperation } } access
            && access.Operation == read;

    /// <summary>
    /// Whether what is handed to <paramref name="parameter"/> is told from another delegate: a record's own parameter, which its
    /// equality compares, and one the body takes off an event, compares, or hands to a parameter that is.
    /// </summary>
    private static bool TellsApart(IParameterSymbol parameter, Compilation compilation) =>
        TellsApart(parameter, compilation, new(SymbolEqualityComparer.Default));

    private static bool TellsApart(IParameterSymbol parameter, Compilation compilation, HashSet<ISymbol> asked)
    {
        if (!asked.Add(parameter) || parameter.ContainingSymbol is not IMethodSymbol method || method.ReadDeclarations().IsEmpty) return false;
        if (parameter.ContainingType is { IsRecord: true } && parameter.IsPrimaryConstructorParameter()) return true;
        return method.ReadDeclarations().Select(reference => reference.GetSyntax())
            .Select(syntax => compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax)).OfType<IOperation>()
            .SelectMany(body => body.Descendants()).OfType<IParameterReferenceOperation>()
            .Where(read => SymbolEqualityComparer.Default.Equals(read.Parameter, parameter)).Any(IsTold);

        bool IsTold(IOperation read)
        {
            while (read.Parent is IConversionOperation or IDelegateCreationOperation or IParenthesizedOperation) read = read.Parent;
            return read.Parent switch
            {
                IEventAssignmentOperation { Adds: false } => true,
                ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.Subtract } => true,
                IBinaryOperation { OperatorKind: BinaryOperatorKind.Subtract } => true,
                IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals } compared =>
                    !IsNull(compared.LeftOperand) && !IsNull(compared.RightOperand),
                IArgumentOperation { Parameter: { } next, Parent: IInvocationOperation { TargetMethod: var called } } =>
                    called.Name is nameof(Equals) or nameof(ReferenceEquals) || TellsApart(next.OriginalDefinition, compilation, asked),
                IArgumentOperation { Parameter: { } next } => TellsApart(next.OriginalDefinition, compilation, asked),
                _ => false,
            };
        }
    }

    private static bool IsNull(IOperation value) => value.ConstantValue is { HasValue: true, Value: null }
        || value is IConversionOperation { Operand: var converted } && IsNull(converted);
}
