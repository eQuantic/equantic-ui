using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members an expression runs that its text does not name, asked of the bound tree where every expression is
/// converted (<see cref="CSharpToJsConverter.ConvertIr"/>), whichever strategy wrote it (#3278). C# calls <c>Equals</c> for
/// <c>a == b</c> over two records, <c>GetAwaiter</c> for an <c>await</c>, <c>Slice</c> for a range and <c>Add</c> for an element of an initializer, and .NET's own code
/// calls <c>GetEnumerator</c> on a sequence handed to it, <c>CompareTo</c> on what it orders and <c>IFormattable</c>'s
/// <c>ToString</c> on what it formats. A twin leaves a <c>[ServerOnly]</c> member out, so each of those reached a member the browser does not have, and
/// the build, which asked only the names it read, said nothing: a sort threw, and a comparison answered by the members the
/// server's own <c>Equals</c> never reads. The refusal is EQ2010 at the expression that makes the call, with the member named.
/// <para>
/// A call that is named is asked here as well, since a strategy that knows a method by its name writes it before the fence on
/// a call is reached: <c>d.Dispose()</c> through an <c>IDisposable</c> was one.
/// </para>
/// <para>
/// A refusal the strategy told already is not told again, here or within what the member is read off.
/// </para>
/// </summary>
internal static class UnnamedCalls
{
    /// <summary>Refuses, at <paramref name="expression"/> or at the operand the member is run on, each member that stays on
    /// the server which the expression runs.</summary>
    internal static void Fence(ExpressionSyntax expression, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(expression) is not { } operation) return;
        InAHole(operation, expression, context);
        switch (operation)
        {
            case IInvocationOperation call:
                Call(call, expression, context);
                break;
            case IObjectCreationOperation { Constructor: { } constructor } creation:
                Hands(constructor, creation.Arguments, expression, context);
                foreach (var one in creation.Initializer?.Initializers ?? []) Initializes(one, creation.Type, isMade: true, context);
                break;
            case ICollectionExpressionOperation { ConstructMethod: { } constructed } made:
                if (Runs(constructed, expression, null, context)) break;
                Finds(constructed, [], expression, context);
                // The Add of each element of a type of the app's, which the bound tree does not hold (#3286).
                if (context.SemanticModel is { } model)
                    foreach (var (element, add) in CollectionOfAType.Adds(made, model)) Runs(add, element, made.Type, context);
                break;
            case IMethodReferenceOperation { Instance: { } held, Method: { IsStatic: false } equality }:
                Equals(equality, held, expression, context);
                break;
            case IPropertyReferenceOperation { Property.IsIndexer: true } read:
                Finds(read.Property, read.Arguments, expression, context);
                break;
            case IAssignmentOperation written:
                Places(written.Target, context);
                break;
            case IIncrementOrDecrementOperation written:
                Places(written.Target, context);
                break;
            case IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals, OperatorMethod: { } equality } two
                when IsOfARecord(equality) && !IsNull(two.LeftOperand) && !IsNull(two.RightOperand):
                UnnamedEquality.Refuses(TypeOf(two.LeftOperand), equatable: true, expression, context);
                break;
            case ITupleBinaryOperation two:
                Compares(two.LeftOperand, TypeOf(two.LeftOperand), two.RightOperand, TypeOf(two.RightOperand), expression, context);
                break;
            case IAwaitOperation awaited when context.SemanticHelper.AwaitInfo(expression) is { GetAwaiterMethod: { } awaiter } info:
                if (!Runs(awaiter, expression, awaited.Operation.Type, context)
                    && !(info.GetResultMethod is { } result && Runs(result, expression, awaiter.ReturnType, context))
                    && Continuation(awaiter.ReturnType) is { } resumed)
                    Runs(resumed, expression, awaiter.ReturnType, context);
                break;
            case IImplicitIndexerReferenceOperation taken:
                Runs(taken.IndexerSymbol, expression, taken.Instance.Type, context);
                break;
            case IInterpolatedStringOperation text:
                Writes(text, expression, context);
                break;
            case ITranslatedQueryOperation query:
                Queries(query.Operation, context);
                break;
        }
    }

    /// <summary>The <c>Slice</c> a list pattern's <c>..</c> takes its part through: none is called where the part has no
    /// pattern of its own, or is discarded.</summary>
    internal static void Fence(SlicePatternSyntax slice, ConversionContext context)
    {
        if (slice.Pattern is not (null or DiscardPatternSyntax or VarPatternSyntax { Designation: DiscardDesignationSyntax })
            && context.SemanticHelper.GetOperation(slice) is ISlicePatternOperation { SliceSymbol: { } taken } bound)
            Runs(taken, slice, bound.InputType, context);
    }

    private static void Call(IInvocationOperation call, SyntaxNode at, ConversionContext context)
    {
        var called = call.TargetMethod;
        // Through object, ToString and GetHashCode are asked of every value the browser holds, and a type that leaves
        // its own on the server is refused where it declares it (TwinOwnMembers).
        if (called.ContainingType?.SpecialType != SpecialType.System_Object && Runs(called, at, call.Instance?.Type, context)) return;
        if (called is { Name: nameof(Equals), IsStatic: true, ContainingType.SpecialType: SpecialType.System_Object })
        {
            // A null on either side is answered with no Equals run.
            if (!call.Arguments.Any(argument => IsNull(argument.Value)))
                UnnamedEquality.Refuses(TypeOf(call.Arguments.First(argument => argument.Parameter?.Ordinal == 0).Value), equatable: false, at, context, ofAnyValue: true);
            return;
        }
        if (call.Instance is { } held)
        {
            // EqualityComparer<T>.Default asks the T.
            if (called is { Name: nameof(Equals), ContainingType.TypeArguments: [var compared] } && held.AsksForTheDefaultOrder())
            {
                if (!Told(at, context)) UnnamedEquality.Refuses(compared, equatable: true, at, context);
            }
            else Equals(called, held, at, context);
        }
        Hands(called, call.Arguments, at, context);
    }

    /// <summary>What an initializer runs for one of its parts: the <c>Add</c> of an element, and what the collection of a member finds an
    /// element or a key by, <c>new Shop { Sold = { item } }</c>. The one that is made there is asked for that where it is made
    /// (<paramref name="isMade"/>).</summary>
    private static void Initializes(IOperation part, ITypeSymbol? into, bool isMade, ConversionContext context)
    {
        switch (part)
        {
            case IInvocationOperation added:
                if (!Runs(added.TargetMethod, added.Syntax, into, context) && !isMade) Finds(added.TargetMethod, added.Arguments, added.Syntax, context);
                break;
            case ISimpleAssignmentOperation placed when !isMade:
                Places(placed.Target, context);
                break;
            case IMemberInitializerOperation { Initializer.Initializers: var parts } member:
                foreach (var one in parts) Initializes(one, member.InitializedMember.Type, isMade: false, context);
                break;
        }
    }

    /// <summary>Asks the <c>Equals</c> C# writes for a record, called or named by a method group, for the one it runs: the record's own typed
    /// one, or a base's. An <c>Equals</c> of the app's over another type is that one alone, asked where it is named.</summary>
    private static void Equals(IMethodSymbol equality, IOperation held, SyntaxNode at, ConversionContext context)
    {
        if (equality is { Name: nameof(Equals), Parameters: [{ Type: var other }] } && (other.SpecialType == SpecialType.System_Object || IsARecordOf(other, equality.ContainingType))
            && held.Type.TypesItSays().Any(said => said.IsRecord) && !Told(at, context))
            UnnamedEquality.Refuses(held.Type, equatable: true, at, context);
    }

    /// <summary>Whether <paramref name="other"/> is the record <paramref name="type"/>, or one it derives from.</summary>
    private static bool IsARecordOf(ITypeSymbol other, INamedTypeSymbol type)
    {
        for (var at = type; at is { IsRecord: true }; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(other, at)) return true;
        return false;
    }

    /// <summary>What code the build does not write does with what it is handed: it walks a sequence, orders values, finds one by its
    /// equality, and formats them. A method of the app's own does it in a body this asks in its turn.</summary>
    private static void Hands(IMethodSymbol called, IReadOnlyList<IArgumentOperation> arguments, SyntaxNode at, ConversionContext context)
    {
        if (called.Locations.Any(location => location.IsInSource)) return;
        if (!HandsItsSourceOn(called))
            foreach (var argument in arguments)
            {
                var declared = argument.Parameter?.OriginalDefinition.Type;
                if (IsSequence(declared)) Walks(Given(argument.Value), context);
                else if (IsSequence((declared as INamedTypeSymbol)?.DelegateInvokeMethod?.ReturnType)) WalksWhatItAnswers(Given(argument.Value), context);
            }
        Finds(called, arguments, at, context);
        foreach (var value in FormattedBy(called, arguments)) Formats(value.Type, value.Syntax, context);
    }

    /// <summary>Asks the enumeration of each sequence a function handed to .NET's code answers, a part of a <c>SelectMany</c>: what a
    /// lambda returns, and what a method, or a delegate held in a variable, is declared to.</summary>
    private static void WalksWhatItAnswers(IOperation function, ConversionContext context)
    {
        var target = (function as IDelegateCreationOperation)?.Target;
        if (target is IAnonymousFunctionOperation { Body: { } body } lambda)
            foreach (var answer in body.Descendants().OfType<IReturnOperation>().Where(answer => ReferenceEquals(FunctionOf(answer), lambda)))
            {
                if (answer.ReturnedValue is { } sequence) Walks(Given(sequence), context);
            }
        else if (!context.RefusedWithin(context.SemanticHelper.Original(function.Syntax)))
            IterableTwin.FenceEnumeration((target as IMethodReferenceOperation)?.Method.ReturnType ?? (function.Type as INamedTypeSymbol)?.DelegateInvokeMethod?.ReturnType, function.Syntax, context);
    }

    private static IOperation? FunctionOf(IOperation within)
    {
        var at = within.Parent;
        while (at is not (null or IAnonymousFunctionOperation or ILocalFunctionOperation)) at = at.Parent;
        return at;
    }

    /// <summary>Whether <paramref name="called"/> answers the sequence it is handed, or one over it, and walks nothing.</summary>
    internal static bool HandsItsSourceOn(IMethodSymbol called) =>
        called.Name is "AsEnumerable" or "AsReadOnly" or "TryGetNonEnumeratedCount";

    /// <summary>A parameter declared a sequence: one of .NET's interfaces over <c>IEnumerable</c>, which the code that takes
    /// it walks. The declaration decides, and not the type a call gives a <c>T</c>.</summary>
    private static bool IsSequence(ITypeSymbol? declared) =>
        declared is INamedTypeSymbol { TypeKind: TypeKind.Interface } face
        && (IsEnumerable(face) || face.AllInterfaces.Any(IsEnumerable));

    private static bool IsEnumerable(INamedTypeSymbol face) =>
        face.SpecialType == SpecialType.System_Collections_IEnumerable || face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T;

    /// <summary>Asks the enumeration of <paramref name="sequence"/>, unless the one of a part of it was refused: walking
    /// <c>a.Concat(bag)</c> walks the bag.</summary>
    private static void Walks(IOperation sequence, ConversionContext context)
    {
        if (!SequenceOfDotNet.Is(sequence, context) && !context.RefusedWithin(context.SemanticHelper.Original(sequence.Syntax)))
            IterableTwin.FenceEnumeration(sequence.Type, sequence.Syntax, context);
    }

    /// <summary>What <paramref name="called"/> finds a value by: its order, or its equality.</summary>
    private static void Finds(ISymbol called, IReadOnlyList<IArgumentOperation> arguments, SyntaxNode at, ConversionContext context)
    {
        Orders(called, arguments, at, context);
        // A comparer that is handed finds in its own way, and is one the build refuses.
        var finder = arguments.FirstOrDefault(argument => argument.ArgumentKind != ArgumentKind.DefaultValue && argument.Parameter?.Type.IsEqualityComparer() == true);
        if (finder?.Value.AsksForTheDefaultOrder() != false && UnnamedEquality.ComparedBy(called) is { } found && !Told(at, context)) UnnamedEquality.Refuses(found, equatable: true, at, context);
    }

    /// <summary>The indexers a value is written through, which find the place as a read does.</summary>
    private static void Places(IOperation target, ConversionContext context)
    {
        if (Given(target) is IPropertyReferenceOperation { Property.IsIndexer: true } place) Finds(place.Property, place.Arguments, place.Syntax, context);
    }

    /// <summary>The <c>CompareTo</c>, or the comparer's <c>Compare</c>, that <paramref name="called"/> orders by. A sorted
    /// collection made with a comparer is refused for the comparer (<see cref="CollectionComparerExtensions"/>).</summary>
    private static void Orders(ISymbol called, IReadOnlyList<IArgumentOperation> arguments, SyntaxNode at, ConversionContext context)
    {
        if (ValueOrdering.OrderedBy(called) is not { } ordered) return;
        if (arguments.FirstOrDefault(argument => argument.ArgumentKind != ArgumentKind.DefaultValue && argument.Parameter?.Type.IsCollectionComparer() == true)
                is { } handed && Given(handed.Value) is { } comparer && !comparer.AsksForTheDefaultOrder())
        {
            if (called is not IMethodSymbol { MethodKind: MethodKind.Constructor } && !comparer.IsDotNetsOwn()
                && ContractOf(comparer.Type, "System.Collections.Generic.IComparer`1", "Compare", context, over: ordered) is { } compare)
                Runs(compare, comparer.Syntax, comparer.Type, context);
            return;
        }
        foreach (var value in ValueOrdering.PartsOf(ordered))
        {
            // The default comparer asks a value's IComparable<T> where the T it orders takes one, and its IComparable where not.
            var asked = value.TypesItSays().Select(said => Answer(said, "System.IComparable`1", nameof(IComparable.CompareTo), context, over: value)).FirstOrDefault(found => found is not null)
                ?? ContractOf(value, "System.IComparable", nameof(IComparable.CompareTo), context);
            if (asked is not null) Runs(asked, at, value, context);
        }
    }

    /// <summary>
    /// What <c>==</c> runs over two tuples: each pair of elements' own <c>==</c>, which is the <c>Equals</c> of a record. A pair with
    /// a null in it runs none, and an <c>==</c> the app wrote is a call of its own (<see cref="UserDefinedOperators"/>). The first pair that
    /// is refused is the one told.
    /// </summary>
    private static bool Compares(IOperation? left, ITypeSymbol? leftType, IOperation? right, ITypeSymbol? rightType, SyntaxNode at, ConversionContext context)
    {
        if (left is not null && IsNull(left) || right is not null && IsNull(right)) return false;
        if (Elements(left, leftType) is { } parts && Elements(right, rightType) is { } others)
            return parts.Zip(others).Any(pair => Compares(pair.First.Value, pair.First.Type, pair.Second.Value, pair.Second.Type, at, context));
        return leftType is not null && rightType is not null && EqualityOf(leftType, rightType, at, context) is { } equality && IsOfARecord(equality)
            && UnnamedEquality.Refuses(leftType, equatable: true, at, context);
    }

    /// <summary>The elements of a tuple, each by its type and by its value where the code writes the tuple there: one with a null in it has
    /// no type. Null for what is no tuple.</summary>
    private static IReadOnlyList<(IOperation? Value, ITypeSymbol? Type)>? Elements(IOperation? value, ITypeSymbol? type) =>
        value is not null && Given(value) is ITupleOperation written ? written.Elements.Select(element => ((IOperation?)element, TypeOf(element))).ToList()
        : type.UnwrapNullable() is INamedTypeSymbol { IsTupleType: true } tuple ? tuple.TupleElements.Select(element => ((IOperation?)null, (ITypeSymbol?)element.Type)).ToList()
        : null;

    /// <summary>The <c>==</c> C# binds over a value of each type, asked of the model where the code compares the two: the bound tuple says
    /// none for its elements.</summary>
    private static IMethodSymbol? EqualityOf(ITypeSymbol left, ITypeSymbol right, SyntaxNode at, ConversionContext context)
    {
        static string Of(ITypeSymbol type) => $"default({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})";
        return context.SemanticModel?.GetSpeculativeSymbolInfo(context.SemanticHelper.Original(at).SpanStart,
            SyntaxFactory.ParseExpression($"{Of(left)} == {Of(right)}"), SpeculativeBindingOption.BindAsExpression).Symbol as IMethodSymbol;
    }

    /// <summary>Whether <paramref name="equality"/> is the <c>==</c> C# writes for a record, which asks its <c>Equals</c>: no record
    /// may write that one, and any other a record holds is over another type.</summary>
    private static bool IsOfARecord(IMethodSymbol equality) =>
        equality.ContainingType.IsRecord && equality.Parameters.All(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, equality.ContainingType));

    /// <summary>What an <c>await</c> hands the rest of its method to.</summary>
    private static ISymbol? Continuation(ITypeSymbol awaiter) =>
        new[] { ("System.Runtime.CompilerServices.ICriticalNotifyCompletion", "UnsafeOnCompleted"), ("System.Runtime.CompilerServices.INotifyCompletion", "OnCompleted") }
            .Select(contract => awaiter.AllInterfaces.FirstOrDefault(face => face.ToDisplayString() == contract.Item1)?.GetMembers(contract.Item2).FirstOrDefault())
            .FirstOrDefault(member => member is not null) is { } asked
            ? awaiter.FindImplementationForInterfaceMember(asked) ?? asked
            : null;

    /// <summary>A value an interpolation formats: a hole of a text, or of a handler of .NET's.</summary>
    private static void InAHole(IOperation value, SyntaxNode at, ConversionContext context)
    {
        var parent = value.Parent;
        if (parent is IConversionOperation { IsImplicit: true, OperatorMethod: null } boxing) (value, parent) = (boxing, boxing.Parent);
        if (parent is IInterpolationOperation hole && ReferenceEquals(hole.Expression, value)
            || parent is IArgumentOperation { Parent: IInvocationOperation { Parent: IInterpolatedStringAppendOperation, Instance.Type: { } handler } call }
                && ReferenceEquals(call.Arguments[0], parent) && !handler.Locations.Any(location => location.IsInSource))
            Formats(Given(value).Type, at, context);
    }

    /// <summary>The values .NET formats in <paramref name="called"/>.</summary>
    private static IEnumerable<IOperation> FormattedBy(IMethodSymbol called, IReadOnlyList<IArgumentOperation> arguments) =>
        (called.ContainingType?.ToDisplayString(), called.Name) is ("string", nameof(string.Format)) or ("System.Text.StringBuilder", "AppendFormat") or ("System.Convert", nameof(Convert.ToString))
            ? arguments.SelectMany(argument => Given(argument.Value) switch
            {
                IArrayCreationOperation { Initializer: { } given } => given.ElementValues,
                ICollectionExpressionOperation spread => spread.Elements,
                var value => [value],
            }).Select(Given)
            : [];

    /// <summary>Asks the <c>IFormattable</c> a format asks first. The <c>ToString()</c> every other text asks is refused where a type
    /// leaves its own on the server (<see cref="TwinOwnMembers.RefuseKeptOnTheServer"/>).</summary>
    private static void Formats(ITypeSymbol? type, SyntaxNode at, ConversionContext context)
    {
        var value = type.UnwrapNullable() ?? type;
        if (ContractOf(value, "System.IFormattable", nameof(ToString), context) is { } format) Runs(format, at, value, context);
    }

    /// <summary>What an interpolation runs on the handler it is written into: an <c>Append</c> for each of its parts.</summary>
    private static void Writes(IInterpolatedStringOperation text, SyntaxNode at, ConversionContext context)
    {
        foreach (var call in text.Parts.OfType<IInterpolatedStringAppendOperation>().Select(part => part.AppendCall).OfType<IInvocationOperation>())
            if (Runs(call.TargetMethod, at, call.Instance?.Type, context)) return;
    }

    /// <summary>The operators a query calls, each at the clause that says it. What a clause holds is an expression of its
    /// own.</summary>
    private static void Queries(IOperation operation, ConversionContext context)
    {
        if (Given(operation) is not IInvocationOperation { IsImplicit: true } call) return;
        foreach (var argument in call.Arguments) Queries(argument.Value, context);
        Call(call, call.Syntax, context);
    }

    /// <summary>The member of the contract <paramref name="metadataName"/> which <paramref name="type"/> answers it by
    /// (<see cref="Answer"/>), and the contract's own for a type that does not take it and one derived from it may. Null for a sealed one
    /// that does not, and for <c>object</c> and a type parameter that says nothing of it, where any value may be, and most are no such
    /// type's. A type may take a generic contract several times: <paramref name="over"/> is what it is asked over.</summary>
    private static ISymbol? ContractOf(ITypeSymbol? type, string metadataName, string member, ConversionContext context, ITypeSymbol? over = null)
    {
        var said = type.TypesItSays();
        return said.Select(one => Answer(one, metadataName, member, context, over)).FirstOrDefault(found => found is not null)
            ?? (said.Any(one => one is { TypeKind: TypeKind.Interface } or { IsSealed: false, TypeKind: TypeKind.Class })
                ? (context.SemanticModel?.Compilation ?? context.ProjectCompilation)?.GetTypeByMetadataName(metadataName)?.GetMembers(member).FirstOrDefault()
                : null);
    }

    /// <summary>The member <paramref name="type"/> answers a contract it takes by, the contract's own for an interface, or null where it
    /// does not take it.</summary>
    private static ISymbol? Answer(INamedTypeSymbol type, string metadataName, string member, ConversionContext context, ITypeSymbol? over)
    {
        if ((context.SemanticModel?.Compilation ?? context.ProjectCompilation) is not { } build || build.GetTypeByMetadataName(metadataName) is not { } contract) return null;
        var face = ValueOrdering.AsLookedUp(type, over).Prepend(type).FirstOrDefault(taken => SymbolEqualityComparer.Default.Equals(taken.OriginalDefinition, contract)
            && (over is null || build.ClassifyCommonConversion(over, taken.TypeArguments[0]) is { IsImplicit: true } and ({ IsIdentity: true } or { IsReference: true })));
        return face?.GetMembers(member).FirstOrDefault() is not { } asked ? null
            : type.TypeKind == TypeKind.Interface ? asked : type.FindImplementationForInterfaceMember(asked) ?? asked;
    }

    /// <summary>Refuses <paramref name="member"/> at <paramref name="at"/> where it stays on the server, or a value of
    /// <paramref name="through"/> may answer it with one that does, and answers whether that was told.</summary>
    private static bool Runs(ISymbol member, SyntaxNode at, ITypeSymbol? through, ConversionContext context) =>
        Told(at, context) || member.ReportIfLeftOnTheServer(at, context, through);

    /// <summary>Whether a refusal was told at <paramref name="at"/> already, or at what the member is read off.</summary>
    private static bool Told(SyntaxNode at, ConversionContext context)
    {
        var written = context.SemanticHelper.Original(at);
        return context.Refused.Contains(written)
            || written is InvocationExpressionSyntax call && context.RefusedWithin(call.Expression)
            || written is not InvocationExpressionSyntax && context.RefusedWithin(written);
    }

    /// <summary>The value the code gives, before what C# converts it to where it goes.</summary>
    internal static IOperation Given(IOperation value)
    {
        while (value is IConversionOperation { IsImplicit: true, OperatorMethod: null } or IParenthesizedOperation)
            value = value is IConversionOperation conversion ? conversion.Operand : ((IParenthesizedOperation)value).Operand;
        return value;
    }

    /// <summary>The type of the value the code gives: <c>kin == root</c> converts the <c>Kin</c> to the <c>Root</c> whose <c>==</c> it is, and
    /// runs a <c>Kin</c>'s <c>Equals</c>.</summary>
    private static ITypeSymbol? TypeOf(IOperation value) => Given(value).Type ?? value.Type;

    /// <summary>Whether <paramref name="operand"/> is a null written there: the constant, or the <c>default</c> of a type that holds one.</summary>
    private static bool IsNull(IOperation operand) => Given(operand) switch
    {
        { ConstantValue: { HasValue: true, Value: null } } => true,
        IDefaultValueOperation { Type: { } type } => type.IsReferenceType || type.IsNullableValue(),
        _ => false,
    };
}
