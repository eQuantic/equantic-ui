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
    /// <summary>What is known on the way back from a written value.</summary>
    /// <param name="Compilation">The app's compilation.</param>
    /// <param name="SeenHere">What was asked of the call that is being read, which answers nothing more of itself.</param>
    /// <param name="SeenEverywhere">What was asked of every call.</param>
    /// <param name="Everywhere">Whether a parameter is what each call of generic code hands it, as one is that an object keeps: what reads the
    /// member it is kept in sees none of those calls. Elsewhere it was told by who hands it, and the call read here is asked for what it hands.</param>
    private readonly record struct Reading(Compilation Compilation, HashSet<ISymbol> SeenHere, HashSet<ISymbol> SeenEverywhere, bool Everywhere)
    {
        internal static Reading Of(Compilation compilation) => new(compilation, new(SymbolEqualityComparer.Default), new(SymbolEqualityComparer.Default), false);

        internal HashSet<ISymbol> Seen => Everywhere ? SeenEverywhere : SeenHere;

        internal Reading OfAMember => this with { Everywhere = true };

        internal Reading OfACall => this with { Everywhere = false };
    }

    /// <summary>Whether every value <paramref name="value"/> may be was told its text.</summary>
    internal static bool IsTold(IOperation value, Compilation compilation) => IsTold(value, Reading.Of(compilation));

    /// <summary>Whether every value of the sequence <paramref name="values"/> was told its text: the ones listed there, and those of a
    /// <c>params</c> parameter, which the code that calls it lists or hands whole (<see cref="HandedOver.IsUntold"/>).</summary>
    internal static bool AreTold(IOperation values, Compilation compilation) => AreTold(values, Reading.Of(compilation));

    /// <summary>Whether what <paramref name="use"/> hands to <paramref name="used"/>, the arguments of a call or a construction, what an
    /// initializer or an assignment gives and what it is called on, was told. A method group is called by whoever holds it, with values nobody
    /// here sees.</summary>
    internal static bool AreHanded(IOperation? use, ISymbol used, Compilation compilation) => AreHanded(use, used, Reading.Of(compilation));

    private static bool AreHanded(IOperation? use, ISymbol used, Reading reading)
    {
        return use switch
        {
            IInvocationOperation call => AreListed(call.Arguments) && Are([call.Instance]),
            IObjectCreationOperation made => AreListed(made.Arguments) && Are(GivenBy(made)),
            IMethodReferenceOperation => used is not IMethodSymbol,
            IPropertyReferenceOperation property => AreListed(property.Arguments) && Are([property.Instance, GivenTo(property)]),
            IMemberReferenceOperation member => Are([member.Instance]),
            _ => true,
        };

        bool AreListed(IEnumerable<IArgumentOperation> arguments) => arguments.All(argument => argument.Parameter is { IsParams: true } && argument.Value.Type?.MentionsTypeParameter() == true
            ? AreTold(argument.Value, reading) : Are([argument.Value]));

        bool Are(IEnumerable<IOperation?> values) => values.All(value => value is null || !IsAValue(value.Type) || IsTold(value, reading));
    }

    /// <summary>What an object initializer gives the members of what is made, and what it adds to it.</summary>
    private static IEnumerable<IOperation> GivenBy(IObjectCreationOperation made) => (made.Initializer?.Initializers ?? []).SelectMany(given => given switch
    {
        ISimpleAssignmentOperation write => [write.Value],
        IInvocationOperation added => added.Arguments.Select(argument => argument.Value),
        _ => Enumerable.Empty<IOperation>(),
    });

    /// <summary>What is given to a property where it is named, or null where it is read.</summary>
    private static IOperation? GivenTo(IPropertyReferenceOperation property) => property.Parent switch
    {
        ISimpleAssignmentOperation write when write.Target == property => write.Value,
        ICoalesceAssignmentOperation write when write.Target == property => write.Value,
        _ => null,
    };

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

    private static bool IsTold(IOperation value, Reading reading)
    {
        var seen = reading.Seen;
        return Sources(value, seen, upToABox: false).All(IsOneTold);

        bool All(IEnumerable<IOperation> values) => values.All(each => IsTold(each, reading));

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
                IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } => AskedOfEach(parameter, source) is { } sequence && AreTold(sequence, reading),
                // One a primary constructor takes is kept by the object, like a member.
                IMethodSymbol when reading.Everywhere || parameter.IsPrimaryConstructorParameter() => IsToldEverywhere(parameter, source, reading.OfAMember),
                IMethodSymbol => !seen.Add(parameter) || GivenTo(parameter, source) is { } given && All(given),
                _ => true,
            },
            IFieldReferenceOperation { Instance: { Type.IsTupleType: true } tuple } => IsTold(tuple, reading),
            IMemberReferenceOperation { Member: IFieldSymbol or IPropertySymbol } read when IsToldWhereGiven(source.Type) => IsMembersTold(read.Member.OriginalDefinition, reading.OfAMember),
            // It may answer what it is handed.
            IInvocationOperation { TargetMethod: { IsVirtual: false, IsAbstract: false, IsOverride: false } called } call => AreHanded(call, called, reading)
                && AnswersWhatWasTold(called.OriginalDefinition, reading.OfACall),
            IObjectCreationOperation made => AreItsParts(made.Arguments.Select(argument => argument.Value).Concat(GivenBy(made))),
            IArrayElementReferenceOperation item => AreTold(item.ArrayReference, reading),
            ILocalReferenceOperation { Local: var local } when WalkedBy(local, source) is { } sequence => AreTold(sequence, reading),
            ILocalReferenceOperation { Local: var local } when IsToldWhereGiven(local.Type) && TakenOutOf(local, source) is { } answers => !seen.Add(local) || All(answers),
            ITupleOperation tuple => AreItsParts(tuple.Elements),
            IAnonymousObjectCreationOperation made => AreItsParts(made.Initializers.OfType<ISimpleAssignmentOperation>().Select(member => member.Value)),
            _ => false,
        };
    }

    /// <summary>Whether everything the source gives a member was told.</summary>
    private static bool IsMembersTold(ISymbol member, Reading reading) => !reading.Seen.Add(member) || IsInSource(member)
        && HandedByGenericCode.ToTheMember(member, reading.Compilation).All(value => IsTold(value, reading))
        // A positional record's property is given what the record is made with.
        && (!member.ContainingType.IsRecord || member.ContainingType.InstanceConstructors.SelectMany(made => made.Parameters)
            .FirstOrDefault(parameter => parameter.Name == member.Name && parameter.IsPrimaryConstructorParameter()) is not { } positional
            || IsHandedWhatWasTold(positional, reading));

    /// <summary>Whether what the body of a method answers was told, where what it is handed was.</summary>
    private static bool AnswersWhatWasTold(IMethodSymbol method, Reading reading) => !reading.Seen.Add(method)
        || IsInSource(method) && AnsweredBy(method, reading.Compilation).All(answer => IsTold(answer, reading));

    /// <summary>Whether everything a parameter an object keeps may be was told: what its method gives it, and what each call of generic code
    /// hands it.</summary>
    private static bool IsToldEverywhere(IParameterSymbol parameter, IOperation read, Reading reading) => !reading.Seen.Add(parameter)
        || GivenTo(parameter, read) is { } given && given.All(value => IsTold(value, reading)) && IsHandedWhatWasTold(parameter, reading);

    private static bool IsHandedWhatWasTold(IParameterSymbol parameter, Reading reading) =>
        HandedByGenericCode.ToTheParameter(parameter, reading.Compilation) is { } handed && handed.All(value => IsTold(value, reading));

    private static bool AreTold(IOperation values, Reading reading) => Sources(values, reading.Seen, upToABox: false).All(source => source switch
    {
        IParameterReferenceOperation { Parameter: { IsParams: true } parameter } => GivenTo(parameter, source) is { Count: 0 }
            && (!reading.Everywhere || !reading.Seen.Add(parameter)
                || HandedByGenericCode.ToTheParameter(parameter, reading.Compilation) is { } handed && handed.All(all => AreTold(all, reading))),
        IArrayCreationOperation { Initializer.ElementValues: var listed } => listed.All(value => IsTold(value, reading)),
        ICollectionExpressionOperation { Elements: var listed } => listed.All(value => value is ISpreadOperation { Operand: var spread } ? AreTold(spread, reading) : IsTold(value, reading)),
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

    /// <summary>What a pattern matches where it names <paramref name="variable"/>, <c>value is { } some</c>, or null for a part of a tuple and an
    /// item of a list, which this does not follow, and for a variable no pattern names.</summary>
    private static IOperation? MatchedBy(ILocalSymbol variable, IOperation body)
    {
        var pattern = body.DescendantsAndSelf().FirstOrDefault(each => SymbolEqualityComparer.Default.Equals(variable, each switch
        {
            IDeclarationPatternOperation one => one.DeclaredSymbol,
            IRecursivePatternOperation one => one.DeclaredSymbol,
            _ => null,
        }));
        for (var at = pattern?.Parent; at is not null; at = at.Parent)
            switch (at)
            {
                case INegatedPatternOperation or IBinaryPatternOperation: continue;
                case IIsPatternOperation asked: return asked.Value;
                case ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation choice }: return choice.Value;
                case IPatternCaseClauseOperation { Parent: ISwitchCaseOperation { Parent: ISwitchOperation choice } }: return choice.Value;
                case IPropertySubpatternOperation part: return part.Member;
                default: return null;
            }
        return null;
    }

    /// <summary>Everything the member around <paramref name="read"/> gives a variable of its own, or null where something this does not
    /// follow gives it: a loop, a part of a pattern, a deconstruction and a call that takes it by reference.</summary>
    private static IReadOnlyList<IOperation>? GivenTo(ISymbol variable, IOperation read)
    {
        var body = read;
        while (body.Parent is { } around) body = around;
        var given = new List<IOperation>();
        if (variable is ILocalSymbol local)
        {
            var declared = body.DescendantsAndSelf().OfType<IVariableDeclaratorOperation>()
                .FirstOrDefault(declarator => SymbolEqualityComparer.Default.Equals(declarator.Symbol, variable));
            if (declared is { Syntax: VariableDeclaratorSyntax })
            {
                if (declared.GetVariableInitializer() is { } initializer) given.Add(initializer.Value);
            }
            else if (declared is null && MatchedBy(local, body) is { } matched) given.Add(matched);
            else return null;
        }

        foreach (var named in body.DescendantsAndSelf().Where(each => each is ILocalReferenceOperation { Local: var other } && Is(other)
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

    /// <summary>What the body of <paramref name="method"/> answers.</summary>
    internal static IEnumerable<IOperation> AnsweredBy(IMethodSymbol method, Compilation compilation) =>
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
