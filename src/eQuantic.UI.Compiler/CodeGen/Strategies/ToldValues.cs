using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Which values of a type parameter were told their text. The browser tells one where code that knows its type hands it to a <c>T</c>:
/// an argument, a field, a property (<see cref="Boxing.Handed(IOperation, Ir.JsExpr, ConversionContext)"/>). What a function answers,
/// what a sequence holds and a variable lent by reference reach the generic body with no such place, so what a body writes is followed
/// back to where it had it from (#3365).
/// </summary>
internal static class ToldValues
{
    /// <summary>Whether every value <paramref name="value"/> may be was told its text.</summary>
    internal static bool IsTold(IOperation value, Compilation compilation) => IsTold(value, compilation, new(SymbolEqualityComparer.Default));

    /// <summary>Whether what <paramref name="use"/> hands to <paramref name="used"/>, the arguments of a call or a construction and what
    /// it is called on, was told. A method group is called by whoever holds it, with values nobody here sees.</summary>
    internal static bool AreHanded(IOperation? use, ISymbol used, Compilation compilation)
    {
        return use switch
        {
            IInvocationOperation call => Are(call.Arguments.Select(argument => argument.Value).Append(call.Instance)),
            IObjectCreationOperation made => Are(made.Arguments.Select(argument => argument.Value)),
            IMethodReferenceOperation => used is not IMethodSymbol,
            IMemberReferenceOperation member => Are([member.Instance]),
            _ => true,
        };

        bool Are(IEnumerable<IOperation?> values) => values.All(value => value is null || !IsAValue(value.Type) || IsTold(value, compilation));
    }

    /// <summary>What <paramref name="value"/> may be, through the conversions, the choices and the local variables on the way.</summary>
    internal static IEnumerable<IOperation> Sources(IOperation value) => Sources(value, new(SymbolEqualityComparer.Default), upToABox: true);

    /// <summary>The same. A value C# boxed on the way is the box, whose type goes with it, where <paramref name="upToABox"/> asks for it.</summary>
    private static IEnumerable<IOperation> Sources(IOperation value, HashSet<ISymbol> seen, bool upToABox)
    {
        IEnumerable<IOperation?>? from = value switch
        {
            IParenthesizedOperation around => [around.Operand],
            IConversionOperation { Type: { IsReferenceType: true, TypeKind: not TypeKind.Dynamic }, Operand.Type.IsValueType: true } when upToABox => null,
            IConversionOperation { OperatorMethod: null } converted => [converted.Operand],
            IConditionalOperation choice => [choice.WhenTrue, choice.WhenFalse],
            ICoalesceOperation choice => [choice.Value, choice.WhenNull],
            ISwitchExpressionOperation choice => [.. choice.Arms.Select(arm => arm.Value)],
            IConditionalAccessInstanceOperation => [Asked(value)],
            ISimpleAssignmentOperation given => [given.Value],
            ILocalReferenceOperation { Local: var local } when GivenTo(local, value) is { } given => seen.Add(local) ? [.. given] : [],
            _ => null,
        };
        return from is null ? [value] : from.OfType<IOperation>().SelectMany(each => Sources(each, seen, upToABox));
    }

    private static bool IsTold(IOperation value, Compilation compilation, HashSet<ISymbol> seen)
    {
        return Sources(value, seen, upToABox: false).All(IsOneTold);

        bool All(IEnumerable<IOperation> values) => values.All(each => IsTold(each, compilation, seen));

        bool AreItsParts(IEnumerable<IOperation> parts) => All(parts.Where(part => IsAValue(part.Type)));

        bool IsOneTold(IOperation source) => source switch
        {
            IInstanceReferenceOperation or IDefaultValueOperation or ILiteralOperation => true,
            IParameterReferenceOperation { Parameter: { RefKind: RefKind.None or RefKind.In or RefKind.RefReadOnlyParameter } parameter } when IsToldWhereGiven(parameter.Type) => parameter.ContainingSymbol switch
            {
                IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } => false,
                IMethodSymbol => !seen.Add(parameter) || GivenTo(parameter, source) is { } given && All(given),
                _ => true,
            },
            IFieldReferenceOperation { Instance: { Type.IsTupleType: true } tuple } => IsTold(tuple, compilation, seen),
            IMemberReferenceOperation { Member: IFieldSymbol or IPropertySymbol } read when IsToldWhereGiven(source.Type) => !seen.Add(read.Member.OriginalDefinition)
                || IsInSource(read.Member) && All(GivenToTheMember(read.Member.OriginalDefinition, compilation)),
            IInvocationOperation { TargetMethod: { IsVirtual: false, IsAbstract: false, IsOverride: false } called } => !seen.Add(called.OriginalDefinition)
                || IsInSource(called) && All(AnsweredBy(called.OriginalDefinition, compilation)),
            IObjectCreationOperation made => AreItsParts(made.Arguments.Select(argument => argument.Value)),
            ITupleOperation tuple => AreItsParts(tuple.Elements),
            IAnonymousObjectCreationOperation made => AreItsParts(made.Initializers.OfType<ISimpleAssignmentOperation>().Select(member => member.Value)),
            _ => false,
        };
    }

    /// <summary>Whether a value of the type is one of a type parameter, or holds one in its text: what a delegate answers and a collection
    /// holds is asked where it is read.</summary>
    private static bool IsAValue(ITypeSymbol? type) => type is not null && type.MentionsTypeParameter()
        && (type.TypeKind == TypeKind.TypeParameter || type is INamedTypeSymbol { TypeKind: not TypeKind.Delegate } named
            && (named.IsTupleType || named.IsAnonymousType || named.IsNullableValue() || BoundaryShape.IsPair(named) || IsInSource(named)));

    /// <summary>Whether code that knows the type tells a value where it gives it to a variable of <paramref name="type"/>, or gave it to
    /// the one inside it: a tuple's item and a pair's half are told nothing there.</summary>
    private static bool IsToldWhereGiven(ITypeSymbol? type) => (type?.UnwrapNullable() ?? type) switch
    {
        ITypeParameterSymbol => true,
        INamedTypeSymbol { IsTupleType: false } named => IsInSource(named),
        _ => false,
    };

    private static bool IsInSource(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);

    /// <summary>What a conditional access reads the member of.</summary>
    private static IOperation? Asked(IOperation instance)
    {
        for (var at = instance; at.Parent is { } around; at = around)
            if (around is IConditionalAccessOperation access && access.WhenNotNull == at) return access.Operation;
        return null;
    }

    /// <summary>Everything the member around <paramref name="read"/> gives a variable of its own, or null where something this does not
    /// follow gives it: a loop, a pattern, a deconstruction and a call that takes it by reference.</summary>
    private static IReadOnlyList<IOperation>? GivenTo(ISymbol variable, IOperation read)
    {
        var body = read;
        while (body.Parent is { } around) body = around;
        var given = new List<IOperation>();
        if (variable is ILocalSymbol)
        {
            var declared = body.DescendantsAndSelf().OfType<IVariableDeclaratorOperation>()
                .FirstOrDefault(declarator => SymbolEqualityComparer.Default.Equals(declarator.Symbol, variable));
            if (declared is null || declared.Syntax is not VariableDeclaratorSyntax) return null;
            if (declared.GetVariableInitializer() is { } initializer) given.Add(initializer.Value);
        }

        foreach (var named in body.DescendantsAndSelf().Where(each => each is ILocalReferenceOperation { Local: var local } && Is(local)
                     || each is IParameterReferenceOperation { Parameter: var parameter } && Is(parameter)))
            switch (named.Parent)
            {
                case ISimpleAssignmentOperation write when write.Target == named: given.Add(write.Value); break;
                case ICoalesceAssignmentOperation write when write.Target == named: given.Add(write.Value); break;
                case IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } or ITupleOperation { Parent: IDeconstructionAssignmentOperation }: return null;
            }
        return given;

        bool Is(ISymbol other) => SymbolEqualityComparer.Default.Equals(other, variable);
    }

    /// <summary>Everything the source of its type gives a field or a property, or what its getter answers. Who gives it from outside
    /// knows its type, and tells it there.</summary>
    private static IEnumerable<IOperation> GivenToTheMember(ISymbol member, Compilation compilation)
    {
        if (member is IPropertySymbol { GetMethod: { } getter } && AnsweredBy(getter, compilation).ToList() is { Count: > 0 } answers) return answers;
        return member.ContainingType.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(type => type.DescendantNodes().Where(node => node is AssignmentExpressionSyntax or EqualsValueClauseSyntax)
                .Select(node => compilation.ModelOf(type.SyntaxTree)?.GetOperation(node)))
            .Select(operation => operation switch
            {
                ISimpleAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                ICoalesceAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                IFieldInitializerOperation initializer when initializer.InitializedFields.Any(IsTheMember) => initializer.Value,
                IPropertyInitializerOperation initializer when initializer.InitializedProperties.Any(IsTheMember) => initializer.Value,
                _ => null,
            }).OfType<IOperation>();

        bool IsTheMember(ISymbol other) => SymbolEqualityComparer.Default.Equals(other.OriginalDefinition, member);
    }

    /// <summary>What the body of <paramref name="method"/> answers.</summary>
    private static IEnumerable<IOperation> AnsweredBy(IMethodSymbol method, Compilation compilation) =>
        method.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(declaration => compilation.ModelOf(declaration.SyntaxTree) is { } model
                ? declaration.DescendantNodesAndSelf().Select(node => node switch
                {
                    ReturnStatementSyntax { Expression: { } answer } => model.GetOperation(answer),
                    ArrowExpressionClauseSyntax { Expression: var answer } => model.GetOperation(answer),
                    _ => null,
                })
                : []).OfType<IOperation>();
}
