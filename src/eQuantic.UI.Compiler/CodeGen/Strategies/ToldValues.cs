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

    /// <summary>Whether every value of the sequence <paramref name="values"/> was told its text: the ones listed there, and those of a
    /// <c>params</c> parameter, which the code that calls it lists or hands whole (<see cref="HandedOver.IsUntold"/>).</summary>
    internal static bool AreTold(IOperation values, Compilation compilation) => AreTold(values, compilation, new(SymbolEqualityComparer.Default));

    /// <summary>Whether what <paramref name="use"/> hands to <paramref name="used"/>, the arguments of a call or a construction, what an
    /// initializer gives and what it is called on, was told. A method group is called by whoever holds it, with values nobody here sees.</summary>
    internal static bool AreHanded(IOperation? use, ISymbol used, Compilation compilation)
    {
        return use switch
        {
            IInvocationOperation call => AreListed(call.Arguments) && Are([call.Instance]),
            IObjectCreationOperation made => AreListed(made.Arguments) && Are(GivenBy(made)),
            IMethodReferenceOperation => used is not IMethodSymbol,
            IMemberReferenceOperation member => Are([member.Instance]),
            _ => true,
        };

        bool AreListed(IEnumerable<IArgumentOperation> arguments) => arguments.All(argument => argument.Parameter is { IsParams: true } && argument.Value.Type?.MentionsTypeParameter() == true
            ? AreTold(argument.Value, compilation) : Are([argument.Value]));

        bool Are(IEnumerable<IOperation?> values) => values.All(value => value is null || !IsAValue(value.Type) || IsTold(value, compilation));
    }

    /// <summary>What an object initializer gives the members of what is made.</summary>
    private static IEnumerable<IOperation> GivenBy(IObjectCreationOperation made) =>
        (made.Initializer?.Initializers ?? []).OfType<ISimpleAssignmentOperation>().Select(given => given.Value);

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
            // What answers no value at all.
            IThrowOperation => [],
            IConditionalAccessOperation access => [access.WhenNotNull],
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
            // A value of a type that names no parameter, which a cast takes out of an `object`, was told where it went into it.
            { Type: { } type } when !type.MentionsTypeParameter() => true,
            IParameterReferenceOperation { Parameter: { RefKind: RefKind.Out } parameter } when IsToldWhereGiven(parameter.Type) =>
                !seen.Add(parameter) || GivenTo(parameter, source) is { Count: > 0 } given && All(given),
            IParameterReferenceOperation { Parameter: { RefKind: RefKind.None or RefKind.In or RefKind.RefReadOnlyParameter } parameter } when IsToldWhereGiven(parameter.Type) => parameter.ContainingSymbol switch
            {
                IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } => AskedOfEach(parameter, source) is { } sequence && AreTold(sequence, compilation, seen),
                IMethodSymbol => !seen.Add(parameter) || GivenTo(parameter, source) is { } given && All(given),
                _ => true,
            },
            IFieldReferenceOperation { Instance: { Type.IsTupleType: true } tuple } => IsTold(tuple, compilation, seen),
            IMemberReferenceOperation { Member: IFieldSymbol or IPropertySymbol } read when IsToldWhereGiven(source.Type) => !seen.Add(read.Member.OriginalDefinition)
                || IsInSource(read.Member) && All(GivenToTheMember(read.Member.OriginalDefinition, compilation)),
            IInvocationOperation { TargetMethod: { IsVirtual: false, IsAbstract: false, IsOverride: false } called } => !seen.Add(called.OriginalDefinition)
                || IsInSource(called) && All(AnsweredBy(called.OriginalDefinition, compilation)),
            IObjectCreationOperation made => AreItsParts(made.Arguments.Select(argument => argument.Value).Concat(GivenBy(made))),
            IArrayElementReferenceOperation item => AreTold(item.ArrayReference, compilation, seen),
            ILocalReferenceOperation { Local: var local } when WalkedBy(local, source) is { } sequence => AreTold(sequence, compilation, seen),
            ILocalReferenceOperation { Local: var local } when IsToldWhereGiven(local.Type) && TakenOutOf(local, source) is { } answers => !seen.Add(local) || All(answers),
            ITupleOperation tuple => AreItsParts(tuple.Elements),
            IAnonymousObjectCreationOperation made => AreItsParts(made.Initializers.OfType<ISimpleAssignmentOperation>().Select(member => member.Value)),
            _ => false,
        };
    }

    private static bool AreTold(IOperation values, Compilation compilation, HashSet<ISymbol> seen) => Sources(values, seen, upToABox: false).All(source => source switch
    {
        IParameterReferenceOperation { Parameter: { IsParams: true } parameter } => GivenTo(parameter, source) is { Count: 0 },
        IArrayCreationOperation { Initializer.ElementValues: var listed } => listed.All(value => IsTold(value, compilation, seen)),
        ICollectionExpressionOperation { Elements: var listed } => listed.All(value => value is ISpreadOperation { Operand: var spread } ? AreTold(spread, compilation, seen) : IsTold(value, compilation, seen)),
        _ => false,
    });

    /// <summary>The sequence a loop walks with <paramref name="variable"/>, or null where none declares it.</summary>
    private static IOperation? WalkedBy(ILocalSymbol variable, IOperation read)
    {
        for (var at = read.Parent; at is not null; at = at.Parent)
            if (at is IForEachLoopOperation { LoopControlVariable: IVariableDeclaratorOperation { Symbol: var walked } } loop && SymbolEqualityComparer.Default.Equals(walked, variable))
                return loop.Collection;
        return null;
    }

    /// <summary>The sequence LINQ hands the values of to the lambda that takes <paramref name="parameter"/>, <c>all.Select(one => …)</c>, or
    /// null for a lambda anything else runs.</summary>
    private static IOperation? AskedOfEach(IParameterSymbol parameter, IOperation read)
    {
        var at = read;
        while (at is not null && !(at is IAnonymousFunctionOperation { Symbol: var symbol } && SymbolEqualityComparer.Default.Equals(symbol, parameter.ContainingSymbol))) at = at.Parent;
        while (at is not (null or IArgumentOperation)) at = at.Parent;
        return at is IArgumentOperation { Parent: IInvocationOperation { TargetMethod.ContainingType: var asking } call, Parameter.OriginalDefinition.Type: INamedTypeSymbol { TypeArguments: var taken } }
            && asking.IsNamed("System.Linq.Enumerable") && taken.Length > parameter.Ordinal && taken[parameter.Ordinal] is ITypeParameterSymbol each
                ? call.Arguments.FirstOrDefault(argument => argument.Parameter?.OriginalDefinition.Type.GetEnumerableElementType() is { } held && SymbolEqualityComparer.Default.Equals(held, each))?.Value
                : null;
    }

    /// <summary>What a call gives the variable declared where it is lent, <c>TryGet(out var value)</c>, or null for a call whose code is not
    /// here to read.</summary>
    private static IReadOnlyList<IOperation>? TakenOutOf(ILocalSymbol variable, IOperation read)
    {
        var body = read;
        while (body.Parent is { } around) body = around;
        var lent = body.DescendantsAndSelf().Where(each => each is ILocalReferenceOperation { Local: var local } && SymbolEqualityComparer.Default.Equals(local, variable))
            .Select(each => each.Parent is IDeclarationExpressionOperation declared ? declared.Parent : each.Parent).OfType<IArgumentOperation>()
            .Where(argument => argument.Parameter?.RefKind is RefKind.Out or RefKind.Ref).ToList();
        if (lent is not [{ Parameter: { RefKind: RefKind.Out } parameter, Parent: IInvocationOperation { TargetMethod: { IsVirtual: false, IsAbstract: false, IsOverride: false } called } } argument]
            || argument.SemanticModel?.Compilation is not { } compilation) return null;
        var taken = parameter.OriginalDefinition;
        var given = called.OriginalDefinition.ReadDeclarations().Select(reference => reference.GetSyntax())
            .Select(declaration => compilation.ModelOf(declaration.SyntaxTree)?.GetOperation(declaration)).OfType<IOperation>()
            .SelectMany(code => code.DescendantsAndSelf()).OfType<ISimpleAssignmentOperation>()
            .Where(write => write.Target is IParameterReferenceOperation { Parameter: var written } && SymbolEqualityComparer.Default.Equals(written, taken)).Select(write => write.Value).ToList();
        return given.Count > 0 ? given : null;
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

    /// <summary>Everything the source gives a field or a property, or what its getter answers. Code that knows its type tells it where it gives
    /// it, and other generic code gives what it was handed.</summary>
    internal static IEnumerable<IOperation> GivenToTheMember(ISymbol member, Compilation compilation)
    {
        if (member is IPropertySymbol { GetMethod: { } getter } && AnsweredBy(getter, compilation).ToList() is { Count: > 0 } answers) return answers;
        var inItsType = member.ContainingType.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(type => type.DescendantNodes().Where(node => node is AssignmentExpressionSyntax or EqualsValueClauseSyntax));
        var models = new Dictionary<SyntaxTree, SemanticModel?>();
        return (IsGivenByItsTypeAlone(member) ? inItsType : inItsType.Concat(Written.Of("", compilation, WrittenByGenericCode)[member.Name]).Distinct())
            .Select(node => ModelOf(node.SyntaxTree)?.GetOperation(node))
            .Select(operation => operation switch
            {
                ISimpleAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                ICoalesceAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                IFieldInitializerOperation initializer when initializer.InitializedFields.Any(IsTheMember) => initializer.Value,
                IPropertyInitializerOperation initializer when initializer.InitializedProperties.Any(IsTheMember) => initializer.Value,
                _ => null,
            }).OfType<IOperation>();

        SemanticModel? ModelOf(SyntaxTree tree) => models.TryGetValue(tree, out var known) ? known : models[tree] = compilation.ModelOf(tree);

        bool IsTheMember(ISymbol other) => SymbolEqualityComparer.Default.Equals(other.OriginalDefinition, member);
    }

    private static bool IsGivenByItsTypeAlone(ISymbol member) => member switch
    {
        IFieldSymbol field => field.IsReadOnly || field.DeclaredAccessibility == Accessibility.Private,
        IPropertySymbol { SetMethod: var setter } => setter is null || setter.DeclaredAccessibility == Accessibility.Private,
        _ => true,
    };

    private static readonly SourceAnswers<string, ILookup<string, SyntaxNode>> Written = new();

    /// <summary>Each assignment to a member that generic code makes, by the member's name, anywhere in the build.</summary>
    private static ILookup<string, SyntaxNode> WrittenByGenericCode(string all, Compilation compilation) =>
        compilation.ReferencedCompilations().Prepend(compilation).SelectMany(each => each.SyntaxTrees).SelectMany(tree =>
        {
            // One more in any of them is another answer.
            SourceReads.Note(tree);
            return tree.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(write => write.Left is SimpleNameSyntax or MemberAccessExpressionSyntax
                && write.Ancestors().Any(around => around is TypeDeclarationSyntax { TypeParameterList: not null } or MethodDeclarationSyntax { TypeParameterList: not null }
                    or LocalFunctionStatementSyntax { TypeParameterList: not null }));
        }).ToLookup(write => write.Left is MemberAccessExpressionSyntax { Name: var name } ? name.Identifier.ValueText : ((SimpleNameSyntax)write.Left).Identifier.ValueText, write => (SyntaxNode)write);

    /// <summary>What the body of <paramref name="method"/> answers.</summary>
    private static IEnumerable<IOperation> AnsweredBy(IMethodSymbol method, Compilation compilation) =>
        method.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(declaration => compilation.ModelOf(declaration.SyntaxTree) is { } model
                ? declaration.DescendantNodesAndSelf(inside => inside == declaration || inside is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).Select(node => node switch
                {
                    ReturnStatementSyntax { Expression: { } answer } => model.GetOperation(answer),
                    ArrowExpressionClauseSyntax { Expression: var answer } => model.GetOperation(answer),
                    _ => null,
                })
                : []).OfType<IOperation>();
}
