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
/// Whether a text the browser reads may be null where C#'s flow analysis says it holds one. The analysis is a help to the
/// person who writes the code and not a proof: it forgets nothing at a call, it takes a property to answer what was
/// written to it, it reads a lambda with the state of where it is written, and it takes an array's element for what its
/// type is annotated. None of these warns, .NET reads the null as no text, and <c>nulla</c> was written (#2665).
/// <para>
/// So the flow is believed where nothing else can write: a value that is never written again, read off an object nothing
/// replaces, a variable no nested function shares, what a method answers. Everything else is what it was DECLARED to be. A
/// declaration that says a value is never null is believed too, an array's element apart: what an app hands on from one
/// through a member declared <c>string</c> is not followed.
/// </para>
/// <para>
/// All of that holds where C# warned whoever wrote a null into a text said to hold none. Code of a project that leaves
/// <c>Nullable</c> off, or turns its warnings off, was warned of nothing, and the nulls it hands on are read as texts by every other
/// project of the build, through a member, a lambda's inferred type or a pattern alike. There a text is believed only where nothing
/// can have left it null (<see cref="IsAText"/>, #3321). A package compiled with annotations off is no project of the build: what a
/// page reads of its types came from the server, and each member that says nothing of a null is asked by itself.
/// </para>
/// </summary>
internal static class TextNullness
{
    /// <summary>Whether what <paramref name="read"/> answers may be null whatever C#'s flow analysis says of it.</summary>
    internal static bool Outlives(ExpressionSyntax read, ConversionContext context)
    {
        // The bound tree has no node for either, and answers nothing for the syntax.
        while (read is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
            read = read is ParenthesizedExpressionSyntax grouped ? grouped.Expression : ((PostfixUnaryExpressionSyntax)read).Operand;
        return context.SemanticHelper.GetOperation(read) is { } operation
            // `(held as string)!`: what `as` does not find to be one is null, whatever the `!` says of it.
            && (operation is IConversionOperation { OperatorMethod: null, IsTryCast: true }
                || MayBeNone(operation, [], context)
                || InABuildThatLeavesNullsUnwarned(context) && !IsAText(operation, []));
    }

    /// <summary>Whether what a method answers, by its declaration alone, may be null: one that says so, one that says nothing, and one of
    /// the app's where a null in it was warned of nowhere.</summary>
    internal static bool MayAnswerNone(IMethodSymbol method, ConversionContext context) =>
        IsNullable(method.ReturnType)
        || InABuildThatLeavesNullsUnwarned(context) && !IsDotNets(method.OriginalDefinition, method.OriginalDefinition.ReturnType);

    private static bool InABuildThatLeavesNullsUnwarned(ConversionContext context) =>
        (context.ProjectCompilation ?? context.SemanticModel?.Compilation)?.LeavesNullsUnwarned() == true;

    /// <summary>
    /// Whether what <paramref name="read"/> answers is there whoever wrote it: a constant, a text put together, an object made here, what a
    /// member of .NET's answers, whose annotations are its own, and a variable only ever given those.
    /// </summary>
    private static bool IsAText(IOperation read, HashSet<ISymbol> asked) => read switch
    {
        { ConstantValue: { HasValue: true, Value: var constant } } => constant is not null,
        IInterpolatedStringOperation or IObjectCreationOperation or IInstanceReferenceOperation => true,
        IBinaryOperation { OperatorMethod: null, OperatorKind: BinaryOperatorKind.Add } => true,
        // What `as` does not find to be one is null.
        IConversionOperation { OperatorMethod: null, IsTryCast: false } cast => IsAText(cast.Operand, asked),
        IConditionalOperation { WhenFalse: { } other } either => IsAText(either.WhenTrue, asked) && IsAText(other, asked),
        ISwitchExpressionOperation arms => arms.Arms.All(arm => IsAText(arm.Value, asked)),
        ICoalesceOperation second => IsAText(second.WhenNull, asked),
        ISimpleAssignmentOperation written => IsAText(written.Value, asked),
        ICoalesceAssignmentOperation filled => IsAText(filled.Value, asked),
        IInvocationOperation { TargetMethod.OriginalDefinition: var method } => IsDotNets(method, method.ReturnType),
        IPropertyReferenceOperation { Property.OriginalDefinition: var property } => IsDotNets(property, property.Type),
        IFieldReferenceOperation { Field.OriginalDefinition: var field } => IsDotNets(field, field.Type),
        // One written from itself is what the other writes make of it.
        ILocalReferenceOperation { Local: var local } => !asked.Add(local)
            || WritesAround(read).Of.TryGetValue(local, out var written)
                && written.All(each => each is { TakesNoNull: true, IsAnOut: false } || each.Value is { } value && IsAText(value, asked)),
        _ => false,
    };

    /// <summary>Whether <paramref name="member"/> is one of .NET's that says its answer is never null, and that no code of the app's
    /// overrides. What answers a type parameter answers what the app put there, and so does an element of a tuple, whose name leaves
    /// no type parameter to see (<c>pair.Name</c>). A type the source declares is not .NET's, whatever namespace it is written in.</summary>
    private static bool IsDotNets(ISymbol member, ITypeSymbol answer) =>
        answer is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.NotAnnotated } and not ITypeParameterSymbol
        && member.ContainingType is { IsTupleType: false } declaring && BoundaryShape.IsPlatform(declaring)
        && !declaring.Locations.Any(location => location.IsInSource)
        && (member is { IsVirtual: false, IsAbstract: false, IsOverride: false } || member.ContainingType is { IsSealed: true } or { IsValueType: true });

    private static bool MayBeNone(IOperation read, HashSet<ISymbol> asked, ConversionContext context) => read switch
    {
        IConversionOperation { OperatorMethod: null } cast => MayBeNone(cast.Operand, asked, context),
        IConditionalOperation { WhenFalse: { } other } either => MayBeNone(either.WhenTrue, asked, context) || MayBeNone(other, asked, context),
        ISwitchExpressionOperation arms => arms.Arms.Any(arm => MayBeNone(arm.Value, asked, context)),
        ICoalesceOperation second => MayBeNone(second.WhenNull, asked, context),
        IConditionalAccessOperation guarded => MayBeNone(guarded.WhenNotNull, asked, context),
        ISimpleAssignmentOperation written => MayBeNone(written.Value, asked, context),
        ICoalesceAssignmentOperation filled => MayBeNone(filled.Value, asked, context),
        // The elements a new array starts with are null, whatever their type is annotated.
        IArrayElementReferenceOperation => true,
        IPropertyReferenceOperation { Property: { IsIndexer: true, ContainingType: var span } } when IsASpan(span) => true,
        // `s[^1]`, over a span and over a list, whose elements are what they were declared.
        IImplicitIndexerReferenceOperation fromTheEnd =>
            IsASpan(fromTheEnd.Instance.Type) || fromTheEnd.IndexerSymbol is IPropertySymbol { Type: var held } && IsNullable(held),
        IFieldReferenceOperation { Field: { IsConst: false } field } => SaysNothing(field.Type) || IsNullable(field.Type) && !Stays(read) || SaysNull(field),
        IPropertyReferenceOperation { Property: var property } => SaysNothing(property.Type) || IsNullable(property.Type) && !Stays(read) || SaysNull(property),
        IInvocationOperation { TargetMethod: var method } => SaysNothing(method.ReturnType),
        IBinaryOperation { OperatorMethod: { } by } => SaysNothing(by.ReturnType),
        IUnaryOperation { OperatorMethod: { } by } => SaysNothing(by.ReturnType),
        IConversionOperation { OperatorMethod: { } by } => SaysNothing(by.ReturnType),
        ILocalReferenceOperation { Local: var local } => asked.Add(local) && Holds(local, read, asked, context),
        IParameterReferenceOperation { Parameter: var parameter } =>
            IsAPrimaryConstructors(parameter, read) ? IsNullable(parameter.Type)
                : SaysNothing(parameter.Type) || asked.Add(parameter) && Holds(parameter, read, asked, context),
        _ => false,
    };

    /// <summary>Whether <paramref name="type"/> is declared to hold a null, or does not say: code with nullable off.</summary>
    private static bool IsNullable(ITypeSymbol type) => type.NullableAnnotation != NullableAnnotation.NotAnnotated;

    /// <summary>Whether <paramref name="type"/> is one of code that has annotations off, whose nulls flow takes for texts.</summary>
    private static bool SaysNothing(ITypeSymbol? type) => type is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.None };

    /// <summary>A member that may answer a null its type does not say: <c>[AllowNull] string Name</c>, <c>[MaybeNull]</c>.</summary>
    private static bool SaysNull(ISymbol member) =>
        member.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "AllowNullAttribute" or "MaybeNullAttribute");

    /// <summary>
    /// Whether a read answers the same each time, whoever runs between two of them: a member nothing writes once its object is
    /// built, read off <c>this</c>, off another such member, or off a variable nothing replaces where flow does not look.
    /// <c>_p.Nick</c> of a record is not one while <c>_p</c> can hold another record (#2665).
    /// </summary>
    private static bool Stays(IOperation? read) => read switch
    {
        null or IInstanceReferenceOperation => true,
        IConversionOperation { OperatorMethod: null } cast => Stays(cast.Operand),
        IFieldReferenceOperation { Field: { IsReadOnly: true } or { IsConst: true } } field => Stays(field.Instance),
        IPropertyReferenceOperation { Property: var property } reference => KeepsWhatItHolds(property) && Stays(reference.Instance),
        ILocalReferenceOperation { Local: var local } => !IsReplacedElsewhere(local, read),
        IParameterReferenceOperation { Parameter: var parameter } => !IsAPrimaryConstructors(parameter, read) && !IsReplacedElsewhere(parameter, read),
        _ => false,
    };

    /// <summary>Whether a nested function shares a variable that is written again after its first value.</summary>
    private static bool IsReplacedElsewhere(ISymbol variable, IOperation read)
    {
        var writes = WritesAround(read);
        return writes.Shared.Contains(variable) && writes.Of.TryGetValue(variable, out var written)
            && written.Count > (variable is IParameterSymbol ? 0 : 1);
    }

    /// <summary>A property nothing writes once its object is built, and whose getter runs no code: what flow says of it stands.</summary>
    private static bool KeepsWhatItHolds(IPropertySymbol property) =>
        !property.IsIndexer && property is { IsVirtual: false, IsAbstract: false, IsOverride: false, ContainingType.TypeKind: not TypeKind.Interface }
        && property.SetMethod is null or { IsInitOnly: true }
        && (property.ReadDeclarations().FirstOrDefault()?.GetSyntax() switch
        {
            PropertyDeclarationSyntax { ExpressionBody: null, AccessorList.Accessors: var accessors } =>
                accessors.All(accessor => accessor is { Body: null, ExpressionBody: null }),
            // A positional record's.
            ParameterSyntax => true,
            // An assembly's says nothing of its getter: an `init` beside it is an auto-property's.
            null => property.SetMethod is not null,
            _ => false,
        });

    /// <summary>
    /// Whether a variable or a parameter may hold a null flow does not see: one written to it from what itself may be one
    /// (<c>var t = parts[0]</c>, a <c>foreach</c> over an array), or, where a lambda or a local function shares the
    /// variable, any null written to it, since flow follows the text of the code and not who runs when.
    /// </summary>
    private static bool Holds(ISymbol variable, IOperation read, HashSet<ISymbol> asked, ConversionContext context)
    {
        var writes = WritesAround(read);
        if (!writes.Of.TryGetValue(variable, out var written)) return false;
        var shared = writes.Shared.Contains(variable);
        return written.Any(each => each switch
        {
            { TakesNoNull: true } => false,
            { IsAnElement: true } => true,
            { Value: { } value } => MayBeNone(value, asked, context) || shared && FlowSaysNull(value, context),
            _ => shared,
        });
    }

    private static Written WritesAround(IOperation read)
    {
        var member = read;
        while (member.Parent is { } parent) member = parent;
        return Writes.GetValue(member, Read);
    }

    /// <summary>What is written to a variable: a value, an element of an array or a span whatever holds it, as is one whose type says
    /// nothing of a null, or something with no value of its own to read. The first value a pattern or an <c>out</c> gives (<c>o is Person p</c>, <c>out var p</c>)
    /// is what flow says of it, and is counted so that a write after it is known to be a second one. What an <c>out</c> gives is
    /// what the method says of it, where a pattern has seen that a value is there.</summary>
    private readonly record struct Write(IOperation? Value, bool IsAnElement = false, bool TakesNoNull = false, bool IsAnOut = false)
    {
        /// <summary>What is written with no value of its own to read, of which <paramref name="type"/> is all there is to say.</summary>
        internal static Write Of(ITypeSymbol? type) => new(null, IsAnElement: SaysNothing(type));
    }

    /// <summary>A member's variables: what is written to each, and which a nested function shares.</summary>
    private sealed record Written(Dictionary<ISymbol, List<Write>> Of, HashSet<ISymbol> Shared);

    /// <summary>Read once for each member: a text is read many times in one.</summary>
    private static readonly ConditionalWeakTable<IOperation, Written> Writes = new();

    private static Written Read(IOperation member)
    {
        var written = new Written(new(SymbolEqualityComparer.Default), new(SymbolEqualityComparer.Default));
        foreach (var operation in member.DescendantsAndSelf())
        {
            switch (operation)
            {
                case IVariableDeclaratorOperation declared when (declared.Initializer ?? (declared.Parent as IVariableDeclarationOperation)?.Initializer) is { Value: var first }:
                    Add(declared.Symbol, new Write(first));
                    break;
                // An element of any other collection is what its type says, and nothing writes the variable again.
                case IForEachLoopOperation { LoopControlVariable: IVariableDeclaratorOperation { Symbol: var each }, Collection: var over }
                    when Unconverted(over) is var held && (IsAnArrayOfItsOwn(held) || SaysNothing(held.Type?.GetEnumerableElementType())):
                    Add(each, new Write(null, IsAnElement: true));
                    break;
                // `foreach (var (key, name) in map)`.
                case IForEachLoopOperation { LoopControlVariable: ITupleOperation or IDeclarationExpressionOperation, Collection: var over } each:
                    Take(each.LoopControlVariable, null, Unconverted(over).Type?.GetEnumerableElementType(), ofALoop: true);
                    break;
                case ISimpleAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } assigned:
                    Add(assigned, new Write(value));
                    break;
                case ICoalesceAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } filled:
                    Add(filled, new Write(value));
                    break;
                // `text += money`, by an operator of a type's own: what it answers is what is written, and C#'s own `+` leaves a text.
                case ICompoundAssignmentOperation { Target: var target } compound when !StringConversion.AddsText(compound) && Variable(target) is { } added:
                    Add(added, Write.Of(compound.OperatorMethod?.ReturnType));
                    break;
                case IDeconstructionAssignmentOperation apart:
                    Take(apart.Target, apart.Value, apart.Value.Type);
                    break;
                // `parts[0] is var t`, `[var first, ..]`: a pattern that takes a null takes it as it is.
                case IDeclarationPatternOperation { MatchesNull: true, DeclaredSymbol: ILocalSymbol caught }:
                    Add(caught, Matched(operation));
                    break;
                case IPatternOperation pattern when Named(pattern) is { } matched:
                    Add(matched, new Write(null, TakesNoNull: true));
                    break;
                case IArgumentOperation { Value: IDeclarationExpressionOperation { Expression: ILocalReferenceOperation { Local: var made } } } given:
                    Add(made, SaysNothing(given.Parameter?.Type) ? Write.Of(given.Parameter!.Type) : new Write(null, TakesNoNull: true, IsAnOut: true));
                    break;
                // `Clear(ref s)`: a write with no value of its own to read.
                case IArgumentOperation { Parameter: { RefKind: RefKind.Ref or RefKind.Out } taken, Value: var handed } when Variable(handed) is { } lent:
                    Add(lent, Write.Of(taken.Type));
                    break;
            }
            if (Variable(operation) is { } named && IsShared(operation, named)) written.Shared.Add(named);
        }
        return written;

        void Add(ISymbol variable, Write value)
        {
            if (!written.Of.TryGetValue(variable, out var values)) written.Of[variable] = values = [];
            values.Add(value);
        }

        // `(first, n) = (parts[0], 1)`: each variable takes its own part, and one of a value no tuple spells out takes no value to read,
        // only what `held` says of it. One of a loop's elements is what its type says, as a loop's own variable is.
        void Take(IOperation target, IOperation? value, ITypeSymbol? held, bool ofALoop = false)
        {
            while (target is IDeclarationExpressionOperation declares) target = declares.Expression;
            if (value is not null) (value, held) = (Unconverted(value), Unconverted(value).Type);
            if (target is ITupleOperation { Elements: var places })
                for (var i = 0; i < places.Length; i++)
                {
                    var part = value is ITupleOperation { Elements: var parts } && parts.Length == places.Length ? parts[i] : null;
                    Take(places[i], part, PartOf(held, i, places.Length), ofALoop);
                }
            else if (Variable(target) is { } taken && (!ofALoop || SaysNothing(held)))
                Add(taken, value is null ? Write.Of(held) : new Write(value));
        }
    }

    /// <summary>The type of one of the parts C# takes a value of <paramref name="type"/> apart into: an element of a tuple, or what its
    /// <c>Deconstruct</c> gives.</summary>
    private static ITypeSymbol? PartOf(ITypeSymbol? type, int index, int count) => type switch
    {
        INamedTypeSymbol { IsTupleType: true, TupleElements: var elements } => elements.Length == count ? elements[index].Type : null,
        not null => type.GetMembers("Deconstruct").OfType<IMethodSymbol>().FirstOrDefault(method => method.Parameters.Length == count)?.Parameters[index].Type,
        _ => null,
    };

    /// <summary>What a pattern that names a variable is matched with: the value of the <c>is</c> or the <c>switch</c> it stands in,
    /// or an element of the array a list pattern takes apart.</summary>
    private static Write Matched(IOperation pattern) => pattern.Parent switch
    {
        IIsPatternOperation test => new Write(test.Value),
        ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation choice } => new Write(choice.Value),
        IPatternCaseClauseOperation { Parent.Parent: ISwitchOperation choice } => new Write(choice.Value),
        IListPatternOperation { InputType: var list } =>
            new Write(null, IsAnElement: list is IArrayTypeSymbol || IsASpan(list) || SaysNothing(list.GetEnumerableElementType())),
        IBinaryPatternOperation or INegatedPatternOperation => Matched(pattern.Parent),
        // `(parts[0], n) is (var first, 1)`: each part of a tuple the source spells out is matched with its own.
        IRecursivePatternOperation { DeconstructionSubpatterns: var parts } whole when pattern is IPatternOperation part
            && parts.IndexOf(part) is >= 0 and var at && Matched(whole).Value is { } taken
            && Unconverted(taken) is ITupleOperation { Elements: var values } && values.Length == parts.Length
            => new Write(values[at]),
        // `one is { Name: var name }`: a member, which says it or not.
        _ => Write.Of((pattern as IPatternOperation)?.InputType),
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
            if (SymbolEqualityComparer.Default.Equals(variable.ContainingSymbol, function)) return false;
            return true;
        }
        return false;
    }

    /// <summary>What flow says of a value written, where it is written.</summary>
    private static bool FlowSaysNull(IOperation value, ConversionContext context) =>
        value.ConstantValue is { HasValue: true, Value: null }
        || value.Syntax is ExpressionSyntax syntax && context.SemanticHelper.GetType(syntax) is not { NullableAnnotation: NullableAnnotation.NotAnnotated };

    /// <summary>A parameter of a primary constructor read by another member, which the instance holds as a field does.</summary>
    private static bool IsAPrimaryConstructors(IParameterSymbol parameter, IOperation read) =>
        parameter.ReadDeclarations().FirstOrDefault()?.GetSyntax() is { Parent.Parent: TypeDeclarationSyntax type }
        && read.Syntax.FirstAncestorOrSelf<MemberDeclarationSyntax>() != type;

    /// <summary>Whether a loop is over an array or a span whose elements nobody may have written. What a call answers holds
    /// what its type says, <c>text.Split(' ')</c>, and so does an array written with its elements, a <c>readonly</c> field's
    /// included.</summary>
    private static bool IsAnArrayOfItsOwn(IOperation collection) =>
        (collection.Type is IArrayTypeSymbol || IsASpan(collection.Type))
        && collection is not (IInvocationOperation or IArrayCreationOperation { Initializer: not null } or ICollectionExpressionOperation)
        && !(collection is IFieldReferenceOperation { Field: { IsReadOnly: true } field } && IsWrittenWithItsElements(field));

    private static bool IsWrittenWithItsElements(IFieldSymbol field) =>
        field.ReadDeclarations().FirstOrDefault()?.GetSyntax() is VariableDeclaratorSyntax
        {
            Initializer.Value: CollectionExpressionSyntax or ImplicitArrayCreationExpressionSyntax or InitializerExpressionSyntax
                or ArrayCreationExpressionSyntax { Initializer: not null },
        }
        && !IsWrittenInAConstructor(field);

    /// <summary>Whether a constructor gives a <c>readonly</c> field another value than the one it is declared with.</summary>
    private static bool IsWrittenInAConstructor(IFieldSymbol field) =>
        field.ContainingType.ReadDeclarations()
            .SelectMany(type => type.GetSyntax().ChildNodes().OfType<ConstructorDeclarationSyntax>())
            .SelectMany(constructor => constructor.DescendantNodes())
            .Select(node => node switch
            {
                AssignmentExpressionSyntax { Left: var left } => left,
                ArgumentSyntax { RefKindKeyword.RawKind: not 0, Expression: var lent } => lent,
                _ => null,
            })
            .Any(written => written?.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name => name.Identifier.ValueText == field.Name) == true);

    private static bool IsASpan(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: "Span" or "ReadOnlySpan", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

    private static IOperation Unconverted(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion) operation = conversion.Operand;
        return operation;
    }
}
