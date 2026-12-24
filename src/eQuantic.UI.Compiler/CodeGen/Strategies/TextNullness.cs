using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Whether a text the browser reads may be null where C#'s flow analysis says it holds one. The analysis is a help to the
/// person who writes the code and not a proof: it forgets nothing at a call, it takes a property to answer what was
/// written to it, it reads a lambda with the state of where it is written, and it takes an array's element for what its
/// type is annotated. None of these warns, .NET reads the null as no text, and <c>nulla</c> was written (#2665).
/// <para>
/// So the flow is believed where nothing else can write: a value that is never written again, a variable no nested function
/// shares, what a method answers. Everything else is what it was DECLARED to be. A declaration that says a value is never
/// null is believed too, since a null there is a warning C# gave.
/// </para>
/// </summary>
internal static class TextNullness
{
    /// <summary>Whether what <paramref name="read"/> answers may be null whatever C#'s flow analysis says of it.</summary>
    internal static bool Outlives(ExpressionSyntax read, ConversionContext context) =>
        context.SemanticHelper.GetOperation(read) is { } operation && MayBeNone(operation, [], context);

    private static bool MayBeNone(IOperation read, HashSet<ISymbol> asked, ConversionContext context) => read switch
    {
        IParenthesizedOperation inner => MayBeNone(inner.Operand, asked, context),
        IConversionOperation { OperatorMethod: null } cast => MayBeNone(cast.Operand, asked, context),
        IConditionalOperation { WhenFalse: { } other } either => MayBeNone(either.WhenTrue, asked, context) || MayBeNone(other, asked, context),
        ISwitchExpressionOperation arms => arms.Arms.Any(arm => MayBeNone(arm.Value, asked, context)),
        ICoalesceOperation second => MayBeNone(second.WhenNull, asked, context),
        IConditionalAccessOperation guarded => MayBeNone(guarded.WhenNotNull, asked, context),
        ISimpleAssignmentOperation written => MayBeNone(written.Value, asked, context),
        // The elements a new array starts with are null, whatever their type is annotated.
        IArrayElementReferenceOperation => true,
        IPropertyReferenceOperation { Property: { IsIndexer: true, ContainingType: var span } } when IsASpan(span) => true,
        IFieldReferenceOperation { Field: { IsConst: false } field } => !field.IsReadOnly && IsNullable(field.Type) || SaysNull(field),
        IPropertyReferenceOperation { Property: var property } => IsNullable(property.Type) && !KeepsWhatItHolds(property) || SaysNull(property),
        ILocalReferenceOperation { Local: var local } => asked.Add(local) && Holds(local, read, asked, context),
        IParameterReferenceOperation { Parameter: var parameter } =>
            IsAPrimaryConstructors(parameter, read) ? IsNullable(parameter.Type) : asked.Add(parameter) && Holds(parameter, read, asked, context),
        _ => false,
    };

    /// <summary>Whether <paramref name="type"/> is declared to hold a null, or does not say: code with nullable off.</summary>
    private static bool IsNullable(ITypeSymbol type) => type.NullableAnnotation != NullableAnnotation.NotAnnotated;

    /// <summary>A member that may answer a null its type does not say: <c>[AllowNull] string Name</c>, <c>[MaybeNull]</c>.</summary>
    private static bool SaysNull(ISymbol member) =>
        member.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "AllowNullAttribute" or "MaybeNullAttribute");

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
        var member = read;
        while (member.Parent is { } parent) member = parent;
        var writes = Writes.GetValue(member, Read);
        if (!writes.Of.TryGetValue(variable, out var written)) return false;
        var shared = writes.Shared.Contains(variable);
        return written.Any(each => each is null ? shared
            : IsAnArrayOfItsOwn(each) || MayBeNone(each, asked, context) || shared && FlowSaysNull(each, context));
    }

    /// <summary>A member's variables: what is written to each, and which a nested function shares.</summary>
    private sealed record Written(Dictionary<ISymbol, List<IOperation?>> Of, HashSet<ISymbol> Shared);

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
                    Add(declared.Symbol, first);
                    break;
                // The collection itself, which says what its elements are.
                case IForEachLoopOperation { LoopControlVariable: IVariableDeclaratorOperation { Symbol: var each }, Collection: var over }:
                    Add(each, Unconverted(over));
                    break;
                case ISimpleAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } assigned:
                    Add(assigned, value);
                    break;
                // `s ??= null`, `(s, n) = (null, 1)`, `Clear(ref s)`: a write with no value of its own to read.
                case ICoalesceAssignmentOperation { Target: var target, Value: var value } when Variable(target) is { } filled:
                    Add(filled, value);
                    break;
                case IDeconstructionAssignmentOperation { Target: ITupleOperation tuple }:
                    foreach (var element in tuple.Elements)
                        if (Variable(element) is { } taken) Add(taken, null);
                    break;
                case IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out, Value: var handed } when Variable(handed) is { } lent:
                    Add(lent, null);
                    break;
            }
            if (Variable(operation) is { } named && IsShared(operation, named)) written.Shared.Add(named);
        }
        return written;

        void Add(ISymbol variable, IOperation? value)
        {
            if (!written.Of.TryGetValue(variable, out var values)) written.Of[variable] = values = [];
            values.Add(value);
        }
    }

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
        };

    private static bool IsASpan(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: "Span" or "ReadOnlySpan", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

    private static IOperation Unconverted(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion) operation = conversion.Operand;
        return operation;
    }
}
