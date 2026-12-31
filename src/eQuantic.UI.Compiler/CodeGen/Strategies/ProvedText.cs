using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Whether a <c>string</c> the browser reads is a text for certain, so JavaScript may add it to another as it is. C# adds nothing for a
/// null, JavaScript the word <c>null</c>, and a type declared <c>string</c> does not say which one arrives: an array starts with nulls and
/// hands them on, <c>null!</c> is written on purpose, a member nobody wrote holds none, and C#'s flow analysis warns of none of it (#2665,
/// #2894).
/// <para>
/// So a declaration is not believed, and a text is PROVED by what makes it: a literal, a concatenation, a hole, what .NET itself answers, a
/// variable each of whose values is one, a member of the app's whose body answers nothing else. Whatever is not proved is read as itself or
/// as the empty text. What the proof misses costs that, and never an answer.
/// </para>
/// <para>An object added to a text is asked the same way, since a class declared to be there may hold none too (<c>(new Shape[1])[0]</c>).</para>
/// </summary>
internal static class ProvedText
{
    /// <summary>Whether what <paramref name="read"/> answers is a text for certain, or null where no bound tree says what it is.</summary>
    internal static bool? Is(ExpressionSyntax read, ConversionContext context)
    {
        // The bound tree has no node for either, and answers nothing for the syntax.
        while (read is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
            read = read is ParenthesizedExpressionSyntax grouped ? grouped.Expression : ((PostfixUnaryExpressionSyntax)read).Operand;
        return context.SemanticHelper.GetOperation(read) is { } operation ? Is(operation, NewlyAsked(), context) : null;
    }

    /// <summary>Whether a <c>ToString</c> or a conversion to a <c>string</c> answers a text for certain wherever that very one runs: .NET's own word,
    /// one C# writes, as a record's is, or what the body of the app's answers.</summary>
    internal static bool IsAnsweredBy(IMethodSymbol method, ConversionContext context) => method.IsImplicitlyDeclared
        || (BoundaryShape.IsPlatform(method.ContainingType)
            ? method.ReturnNullableAnnotation == NullableAnnotation.NotAnnotated
            : SaysOnlyTexts(method.OriginalDefinition, NewlyAsked(), context));

    private static HashSet<ISymbol> NewlyAsked() => new(SymbolEqualityComparer.Default);

    /// <summary>
    /// The proof of one value. What is asked again while it is being proved, a variable that takes its own value, a method that calls itself,
    /// adds nothing to be proved: every other value it may take is asked, and one that is no text settles the whole.
    /// </summary>
    private static bool Is(IOperation value, HashSet<ISymbol> asked, ConversionContext context) => value.ConstantValue is { HasValue: true, Value: var constant }
        ? constant is not null
        : value switch
        {
            IInterpolatedStringOperation or IObjectCreationOperation or IInstanceReferenceOperation => true,
            // `name ?? throw …`: what throws hands on nothing.
            IThrowOperation => true,
            IBinaryOperation or ICompoundAssignmentOperation when value.Type is { SpecialType: SpecialType.System_String } => IsAConcatenation(value),
            // A nullable value that holds none is converted to a null, with no call.
            IConversionOperation { OperatorMethod: { } made } cast => !cast.Operand.Type.IsNullableValue() && Answers(made, asked, context),
            // `o as string` answers a null for any other object.
            IConversionOperation { IsTryCast: true, Operand.Type: not { SpecialType: SpecialType.System_String } } => false,
            IConversionOperation cast => Is(cast.Operand, asked, context),
            IConditionalOperation { WhenFalse: { } otherwise } either => Is(either.WhenTrue, asked, context) && Is(otherwise, asked, context),
            ISwitchExpressionOperation choice => choice.Arms.All(arm => Is(arm.Value, asked, context)),
            // What the type's own conversion of the first answers is the answer, a null included.
            ICoalesceOperation either => (either.ValueConversion.MethodSymbol is not { } made || Answers(made, asked, context)) && Is(either.WhenNull, asked, context),
            ICoalesceAssignmentOperation filled => Is(filled.Value, asked, context),
            ISimpleAssignmentOperation written => Is(written.Value, asked, context),
            IInvocationOperation call => Answers(call.TargetMethod, asked, context),
            // `text[..n]` calls `Substring`, and a type's own range its `Slice`.
            IImplicitIndexerReferenceOperation { IndexerSymbol: IMethodSymbol slice } => Answers(slice, asked, context),
            IPropertyReferenceOperation { Property: var property } => Holds(property, asked, context),
            // One of the app's is empty until its own line runs, a `static readonly` one too, and what runs before may read it. A tuple's item
            // is .NET's field and holds what the app put there.
            IFieldReferenceOperation { Field: { CorrespondingTupleField: null } field } => IsOfDotNet(field, field.OriginalDefinition.Type),
            ILocalReferenceOperation { Local: var local } => TakesOnlyTexts(local, value, asked, context),
            IParameterReferenceOperation { Parameter: var parameter } => TakesOnlyTexts(parameter, value, asked, context),
            _ => false,
        };

    private static bool IsAConcatenation(IOperation sum) => sum is IBinaryOperation { OperatorMethod: null } or ICompoundAssignmentOperation { OperatorMethod: null };

    /// <summary>
    /// Whether a member is .NET's own and declared to answer a <c>string</c>, whose word is taken: no code of the app's runs. A member a type of
    /// the app's may override (<c>Exception.Message</c>) says nothing, and nor does one that hands on what the app gave it, a <c>T</c>.
    /// </summary>
    private static bool IsOfDotNet(ISymbol member, ITypeSymbol answered) =>
        BoundaryShape.IsPlatform(member.ContainingType) && IsFixed(member)
        && answered is { SpecialType: SpecialType.System_String, NullableAnnotation: NullableAnnotation.NotAnnotated };

    /// <summary>Whether a call of the member runs that one, and not another a derived type puts in its place.</summary>
    private static bool IsFixed(ISymbol member) =>
        member is { IsVirtual: false, IsAbstract: false } and ({ IsOverride: false } or { IsSealed: true })
        || member.ContainingType is { IsSealed: true } or { IsValueType: true };

    /// <summary>Whether every value a method answers is a text: .NET's own word, or the body of one of the app's.</summary>
    private static bool Answers(IMethodSymbol method, HashSet<ISymbol> asked, ConversionContext context) =>
        IsOfDotNet(method, method.OriginalDefinition.ReturnType)
        || method is { IsAsync: false, IsIterator: false, MethodKind: not MethodKind.LocalFunction } && IsFixed(method) && SaysOnlyTexts(method.OriginalDefinition, asked, context);

    private static bool Holds(IPropertySymbol property, HashSet<ISymbol> asked, ConversionContext context) =>
        IsOfDotNet(property, property.OriginalDefinition.Type)
        || IsFixed(property) && property.OriginalDefinition is { GetMethod: { } getter } && SaysOnlyTexts(getter, asked, context);

    /// <summary>Whether each value a method or a getter of the app's returns is a text. One with no <c>return</c>, an auto-property's, says
    /// nothing.</summary>
    private static bool SaysOnlyTexts(IMethodSymbol method, HashSet<ISymbol> asked, ConversionContext context) =>
        !asked.Add(method) || ReturnedBy(method, context) is { Count: > 0 } said && said.All(each => Is(each, asked, context));

    /// <summary>
    /// Whether a variable holds a text where it is read: each value written to it is one. Where C#'s flow analysis says it holds none that is
    /// null, a value the same analysis says may be null has been tested since, or replaced: nothing else changes its answer but a <c>!</c>, which
    /// is no test (<c>s = s!</c>), and what the app's annotations teach it (<see cref="Written.Taught"/>). A variable a nested function shares may
    /// have been written by whoever ran since, which flow does not see, unless it has the value it was declared with, and so may one held by
    /// reference, which the caller's variable is too.
    /// </summary>
    private static bool TakesOnlyTexts(ISymbol variable, IOperation read, HashSet<ISymbol> asked, ConversionContext context)
    {
        // What a type's own list hands is a field's to keep, for every member to write.
        if (variable is IParameterSymbol kept && kept.IsPrimaryConstructorParameter()) return false;
        if (variable is IParameterSymbol { RefKind: not RefKind.None } or ILocalSymbol { RefKind: not RefKind.None }) return false;
        var saysNotNull = FlowSays(read, NullableFlowState.NotNull) && !IsForgiven(read);
        if (!asked.Add(variable)) return saysNotNull;
        var writes = WritesAround(read);
        var written = writes.Of.GetValueOrDefault(variable) ?? [];
        // What a caller hands a parameter is what its type says it may be, and no more is known of it.
        var handed = variable is IParameterSymbol parameter ? new[] { new Write(null, SaysNone: OwnsUpToNone(parameter)) } : [];
        var isTested = saysNotNull && !writes.IsTaught && !writes.Taught.Contains(variable)
            && (!writes.Shared.Contains(variable) || !written.Any(each => each.IsAgain));
        return written.Count + handed.Length > 0 && handed.Concat(written).All(each => each switch
        {
            { IsAText: true } => true,
            { SaysNone: true } => isTested,
            { Value: { } value } => isTested && !each.IsDeclared && FlowSays(value, NullableFlowState.MaybeNull) || Is(value, asked, context),
            _ => false,
        });
    }

    /// <summary>Whether a parameter's type says it may hold none, so that only a test has flow say it holds one. Flow takes one marked
    /// <c>[DisallowNull]</c>, or the <c>value</c> of a property marked so, for a text from the start.</summary>
    private static bool OwnsUpToNone(IParameterSymbol parameter) =>
        parameter.Type.NullableAnnotation == NullableAnnotation.Annotated && !Says(parameter, "DisallowNullAttribute")
        && !(parameter.ContainingSymbol is IMethodSymbol { AssociatedSymbol: { } property } && Says(property, "DisallowNullAttribute"));

    /// <summary>What flow says of a value where it is written, which it says nothing of where nullable is off. One a type's own conversion
    /// made is written as the object it was made from, and is what the conversion answered.</summary>
    private static bool FlowSays(IOperation value, NullableFlowState state) =>
        value.Syntax is ExpressionSyntax written && value.SemanticModel?.GetTypeInfo(written) is { } said
        && (value is IConversionOperation { IsImplicit: true } ? said.ConvertedNullability : said.Nullability).FlowState == state;

    /// <summary>Whether the value is written with a <c>!</c>, which has flow say it is not null and the bound tree say nothing.</summary>
    private static bool IsForgiven(IOperation value)
    {
        var written = value.Syntax.Parent;
        while (written is ParenthesizedExpressionSyntax) written = written.Parent;
        return written is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression };
    }

    /// <summary>What a method or a getter of the app's returns, a value for each <c>return</c> of its own. They are bound once for each
    /// compilation, and the file is noted as read every time, whoever bound it first (<see cref="SourceReads"/>).</summary>
    private static IReadOnlyList<IOperation> ReturnedBy(IMethodSymbol method, ConversionContext context)
    {
        var declarations = method.ReadDeclarations();
        return CompilationOf(context) is { } compilation
            ? Returned.GetValue(compilation, _ => new(SymbolEqualityComparer.Default)).GetOrAdd(method, _ => declarations
                .Select(reference => reference.GetSyntax() is ArrowExpressionClauseSyntax getter ? getter.Expression : reference.GetSyntax())
                .Select(syntax => compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax))
                .OfType<IOperation>().Select(Whole).SelectMany(Returns).ToList())
            : [];

        static IEnumerable<IOperation> Returns(IOperation body) => body switch
        {
            IAnonymousFunctionOperation or ILocalFunctionOperation => [],
            IReturnOperation { ReturnedValue: { } value } => [value],
            _ => body.ChildOperations.SelectMany(Returns),
        };
    }

    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<ISymbol, IReadOnlyList<IOperation>>> Returned = new();

    private static Compilation? CompilationOf(ConversionContext context) => context.ProjectCompilation ?? context.SemanticModel?.Compilation;

    private static Written WritesAround(IOperation read) => Writes.GetValue(Whole(read), Read);

    /// <summary>The body or the initializer a value stands in, whole.</summary>
    private static IOperation Whole(IOperation operation)
    {
        while (operation.Parent is { } parent) operation = parent;
        return operation;
    }

    /// <summary>What is written to a variable: a value, a text for certain (<c>o is string s</c>, a loop over what <c>Split</c> answers), a null
    /// its declaration owns up to, or something nothing is known of. One written <c>IsAgain</c> is no part of the variable's declaration, so a
    /// loop may write it many times to the one variable, and one that <c>IsDeclared</c> goes through a type that says it is never null, which
    /// flow believes with no test.</summary>
    private readonly record struct Write(IOperation? Value, bool IsAText = false, bool SaysNone = false, bool IsAgain = false, bool IsDeclared = false);

    /// <summary>
    /// A member's variables: what is written to each, which a nested function shares, and which flow may have been taught by an annotation and
    /// not by a test: a comparison with a value only declared to be there (<c>x == parts[0]</c>), an <c>Equals</c>, an argument the app marks
    /// <c>[NotNull]</c>. <c>IsTaught</c> where a call is said not to return, which teaches flow of every variable: one of the app's, and
    /// <c>Debug.Assert</c>, which does return.
    /// </summary>
    private sealed record Written(Dictionary<ISymbol, List<Write>> Of, HashSet<ISymbol> Shared, HashSet<ISymbol> Taught)
    {
        public bool IsTaught { get; set; }
    }

    /// <summary>Read once for each member: a text is read many times in one.</summary>
    private static readonly ConditionalWeakTable<IOperation, Written> Writes = new();

    private static Written Read(IOperation member)
    {
        var written = new Written(new(SymbolEqualityComparer.Default), new(SymbolEqualityComparer.Default), new(SymbolEqualityComparer.Default));
        foreach (var operation in member.DescendantsAndSelf())
        {
            switch (operation)
            {
                // `ref var r = ref s`: whoever writes `r` writes `s`.
                case IVariableDeclaratorOperation { Symbol.RefKind: not RefKind.None } reference:
                    Lend((reference.Initializer ?? (reference.Parent as IVariableDeclarationOperation)?.Initializer)?.Value);
                    break;
                case ISimpleAssignmentOperation { IsRef: true, Value: var referred }:
                    Lend(referred);
                    break;
                case IVariableDeclaratorOperation declared when (declared.Initializer ?? (declared.Parent as IVariableDeclarationOperation)?.Initializer) is { Value: var first }:
                    Add(declared.Symbol, new Write(first));
                    break;
                case ICatchClauseOperation { ExceptionDeclarationOrExpression: IVariableDeclaratorOperation { Symbol: var thrown } }:
                    Add(thrown, new Write(null, IsAText: true));
                    break;
                case IForEachLoopOperation { LoopControlVariable: IVariableDeclaratorOperation { Symbol: var each } } loop:
                    foreach (var element in Elements(loop)) Add(each, element);
                    break;
                case ISimpleAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } assigned:
                    Add(assigned, new Write(value, IsAgain: true));
                    break;
                case ICoalesceAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } filled:
                    Add(filled, new Write(value, IsAgain: true));
                    break;
                // An operator of the app's answers what it likes.
                case ICompoundAssignmentOperation { OperatorMethod: not null, Target: var target } when Variable(target) is { } added:
                    Add(added, new Write(operation, IsAgain: true));
                    break;
                case IIncrementOrDecrementOperation { OperatorMethod: not null, Target: var target } when Variable(target) is { } stepped:
                    Add(stepped, default);
                    break;
                case IDeconstructionAssignmentOperation apart:
                    Take(apart.Target, apart.Value);
                    break;
                // `parts[0] is var t`, `[var first, ..]`: a pattern that takes a null takes it as it is.
                case IDeclarationPatternOperation { MatchesNull: true, DeclaredSymbol: ILocalSymbol caught }:
                    Add(caught, new Write(Matched(operation)));
                    break;
                case IPatternOperation pattern when Named(pattern) is { } matched:
                    Add(matched, new Write(null, IsAText: true));
                    break;
                // `int.TryParse(s, out var n)`, `Clear(ref s)`: whatever the method writes.
                case IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out, Value: var handed } when Variable(handed) is { } lent:
                    Add(lent, default);
                    break;
                case IArgumentOperation { Value: IDeclarationExpressionOperation { Expression: ILocalReferenceOperation { Local: var made } } }:
                    Add(made, default);
                    break;
            }
            if (Variable(operation) is { } named && IsShared(operation, named)) written.Shared.Add(named);
            foreach (var taught in TaughtBy(operation).SelectMany(each => each.DescendantsAndSelf()).Select(Variable).OfType<ISymbol>()) written.Taught.Add(taught);
            written.IsTaught |= IsSaidNotToReturn(operation);
        }
        return written;

        void Lend(IOperation? referred)
        {
            foreach (var lent in referred?.DescendantsAndSelf().Select(Variable).OfType<ISymbol>() ?? []) Add(lent, default);
        }

        void Add(ISymbol variable, Write value)
        {
            if (!written.Of.TryGetValue(variable, out var values)) written.Of[variable] = values = [];
            values.Add(value);
        }

        // `(first, n) = (parts[0], 1)`: each variable takes its own part, and one of a value no tuple spells out takes no value to read.
        void Take(IOperation target, IOperation? value)
        {
            while (target is IDeclarationExpressionOperation declares) target = declares.Expression;
            if (value is not null) value = Unconverted(value);
            if (target is ITupleOperation places)
                for (var i = 0; i < places.Elements.Length; i++)
                    Take(places.Elements[i], value is ITupleOperation { Elements: var parts } && parts.Length == places.Elements.Length ? parts[i] : null);
            else if (Variable(target) is { } taken) Add(taken, new Write(value, IsAgain: true));
        }
    }

    /// <summary>What flow may take for no null after <paramref name="operation"/> on the word of an annotation. A constant, and a value that is
    /// never null, say what they are.</summary>
    private static IEnumerable<IOperation> TaughtBy(IOperation operation) =>
        Filled(operation).Where(each => Teaches(each.Parameter)).Select(each => each.Value).Concat(Compared(operation));

    /// <summary>What a comparison and an <c>Equals</c> teach with no attribute of their own to read. One the app writes is asked with a
    /// constant too, since it answers what it likes of a null.</summary>
    private static IEnumerable<IOperation> Compared(IOperation operation) => operation switch
    {
        IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals, LeftOperand: var left, RightOperand: var right } compared
            when compared.OperatorMethod is { IsImplicitlyDeclared: false } own && !BoundaryShape.IsPlatform(own.ContainingType)
                || !SaysWhatItIs(left) && !SaysWhatItIs(right) => [left, right],
        IInvocationOperation { TargetMethod.Name: nameof(Equals) or nameof(ReferenceEquals) } asked => asked.ChildOperations,
        _ => [],
    };

    /// <summary>The parameters a value fills with no more than the code written here, each with its value: an argument's, the receiver of an
    /// extension block, the operand of an operator and of a conversion of a type's own.</summary>
    private static IEnumerable<(IParameterSymbol Parameter, IOperation Value)> Filled(IOperation operation) => operation switch
    {
        IArgumentOperation { Parameter: { } parameter, Value: var value } => [(parameter, value)],
        IInvocationOperation { TargetMethod: var called, Instance: { } value } when called.ExtensionBlockReceiver() is { } receiver => [(receiver, value)],
        IPropertyReferenceOperation { Property: var read, Instance: { } value } when read.ExtensionBlockReceiver() is { } receiver => [(receiver, value)],
        IConversionOperation { OperatorMethod.Parameters: [var parameter], Operand: var value } => [(parameter, value)],
        IBinaryOperation { OperatorMethod.Parameters: [var first, var second], LeftOperand: var left, RightOperand: var right } => [(first, left), (second, right)],
        // One of an instance's own takes what is added alone.
        ICompoundAssignmentOperation { OperatorMethod.Parameters: [.., var last], Value: var value } => [(last, value)],
        // No node names what an extension's `GetAwaiter` and its `GetEnumerator` are called on.
        IAwaitOperation { Syntax: AwaitExpressionSyntax written, Operation: var value }
            when Taker(operation.SemanticModel?.GetAwaitExpressionInfo(written).GetAwaiterMethod) is { } receiver => [(receiver, value)],
        IForEachLoopOperation { Syntax: CommonForEachStatementSyntax written, Collection: var value }
            when Taker(operation.SemanticModel?.GetForEachStatementInfo(written).GetEnumeratorMethod) is { } receiver => [(receiver, value)],
        _ => [],
    };

    /// <summary>The parameter an extension that <c>await</c> or a loop calls takes the value by. C# hands on a classic one as it is declared.</summary>
    private static IParameterSymbol? Taker(IMethodSymbol? called) =>
        called is { IsExtensionMethod: true, Parameters: [var first, ..] } ? first : called?.ExtensionBlockReceiver();

    /// <summary>Whether a parameter is said to hold no null once its method returned, where that method is one of the app's or one of .NET's a
    /// type of the app's may answer (<c>IParsable&lt;T&gt;.TryParse</c>).</summary>
    private static bool Teaches(IParameterSymbol parameter) => Says(parameter, "NotNullAttribute", "NotNullWhenAttribute")
        && !(BoundaryShape.IsPlatform(parameter.ContainingType) && IsFixed(parameter.ContainingSymbol));

    private static bool SaysWhatItIs(IOperation value) =>
        Unconverted(value) is { ConstantValue.HasValue: true } or { Type: { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T } };

    private static bool IsSaidNotToReturn(IOperation operation) =>
        operation is IInvocationOperation { TargetMethod: var called } && !BoundaryShape.IsPlatform(called.ContainingType) && Says(called, "DoesNotReturnAttribute")
        || Filled(operation).Any(each => Says(each.Parameter, "DoesNotReturnIfAttribute"));

    private static bool Says(ISymbol symbol, params string[] attributes) =>
        symbol.GetAttributes().Any(attribute => attributes.Contains(attribute.AttributeClass?.Name));

    /// <summary>What a loop hands its variable, one at a time: the elements of an array written in the loop, those of what .NET answers
    /// (<c>text.Split(' ')</c>), whose word is taken, and of any other collection only that it says a null is among them.</summary>
    private static IEnumerable<Write> Elements(IForEachLoopOperation loop)
    {
        var walked = loop.Syntax is CommonForEachStatementSyntax written ? loop.SemanticModel?.GetForEachStatementInfo(written) : null;
        // What a type's own conversion makes of each element is what the variable takes.
        if (walked?.ElementConversion is { IsUserDefined: true, MethodSymbol: { } made })
            return [new Write(null, SaysNone: made.ReturnNullableAnnotation == NullableAnnotation.Annotated)];
        // Only the array's own type says what C# inferred of `new[] { "a", Find() }`.
        var element = loop.Syntax is CommonForEachStatementSyntax { Expression: var collection } && loop.SemanticModel?.GetTypeInfo(collection).Type is IArrayTypeSymbol array
            ? array.ElementNullableAnnotation
            : walked?.ElementType?.NullableAnnotation;
        var ownsUp = element == NullableAnnotation.Annotated;
        return Unconverted(loop.Collection) switch
        {
            IArrayCreationOperation { Initializer.ElementValues: { Length: > 0 } values } => values.Select(value => new Write(value, IsDeclared: !ownsUp)),
            IInvocationOperation { TargetMethod.OriginalDefinition: { ReturnType: IArrayTypeSymbol { ElementType: var answered } } method } when IsOfDotNet(method, answered) =>
                [new Write(null, IsAText: true)],
            _ => [new Write(null, SaysNone: ownsUp)],
        };
    }

    /// <summary>What a pattern that names a variable is matched with, where the code spells it: the value of the <c>is</c> or the <c>switch</c>
    /// it stands in, or its own part of a tuple written there. The bound tree keeps nothing else for it.</summary>
    private static IOperation? Matched(IOperation pattern) => pattern.Parent switch
    {
        IIsPatternOperation test => test.Value,
        ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation choice } => choice.Value,
        IPatternCaseClauseOperation { Parent.Parent: ISwitchOperation choice } => choice.Value,
        IBinaryPatternOperation or INegatedPatternOperation => Matched(pattern.Parent),
        // `(parts[0], n) is (var first, 1)`: each part of a tuple the source spells out is matched with its own.
        IRecursivePatternOperation { DeconstructionSubpatterns: var parts } whole when pattern is IPatternOperation part
            && parts.IndexOf(part) is >= 0 and var at && Matched(whole) is { } taken
            && Unconverted(taken) is ITupleOperation { Elements: var values } && values.Length == parts.Length => values[at],
        _ => null,
    };

    /// <summary>The variable a pattern names: <c>Person p</c>, <c>{ } p</c>, <c>[..] all</c>.</summary>
    private static ILocalSymbol? Named(IPatternOperation pattern) => pattern switch
    {
        IDeclarationPatternOperation typed => typed.DeclaredSymbol as ILocalSymbol,
        IRecursivePatternOperation members => members.DeclaredSymbol as ILocalSymbol,
        IListPatternOperation list => list.DeclaredSymbol as ILocalSymbol,
        _ => null,
    };

    private static ISymbol? Variable(IOperation operation) => operation switch
    {
        ILocalReferenceOperation local => local.Local,
        IParameterReferenceOperation parameter => parameter.Parameter,
        _ => null,
    };

    /// <summary>Whether <paramref name="read"/> stands in a lambda or a local function that does not declare the variable.</summary>
    private static bool IsShared(IOperation read, ISymbol variable)
    {
        for (var at = read.Parent; at is not null; at = at.Parent)
        {
            var function = at switch { IAnonymousFunctionOperation lambda => lambda.Symbol, ILocalFunctionOperation local => local.Symbol, _ => null };
            if (function is null) continue;
            return !SymbolEqualityComparer.Default.Equals(variable.ContainingSymbol, function);
        }
        return false;
    }

    /// <summary>A value before the conversions C# makes around it, up to one a type of its own makes, which answers another value.</summary>
    private static IOperation Unconverted(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true, OperatorMethod: null } conversion) operation = conversion.Operand;
        return operation;
    }
}
