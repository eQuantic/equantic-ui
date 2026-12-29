using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members an expression runs that its text does not name, asked of the bound tree where every expression is
/// converted (<see cref="CSharpToJsConverter.ConvertIr"/>), whichever strategy wrote it (#3278). C# calls <c>Equals</c> for
/// <c>a == b</c> over two records, <c>GetAwaiter</c> for an <c>await</c> and <c>Slice</c> for a range, and .NET's own code
/// calls <c>GetEnumerator</c> on a sequence handed to it, <c>CompareTo</c> on what it orders and <c>ToString</c> on what it
/// writes. A twin leaves a <c>[ServerOnly]</c> member out, so each of those reached a member the browser does not have, and
/// the build, which asked only the names it read, said nothing: a sort threw, and a comparison answered by the members the
/// server's own <c>Equals</c> never reads. The refusal is EQ2010 at the expression that makes the call, with the member named.
/// <para>
/// A call that is named is asked here as well, since a strategy that knows a method by its name writes it before the fence on
/// a call is reached: <c>d.Dispose()</c> through an <c>IDisposable</c> was one.
/// </para>
/// <para>
/// A refusal the strategy told already is not told again, here or within the operand it was told of.
/// </para>
/// </summary>
internal static class UnnamedCalls
{
    /// <summary>Refuses, at <paramref name="expression"/> or at the operand the member is run on, each member that stays on
    /// the server which the expression runs.</summary>
    internal static void Fence(ExpressionSyntax expression, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(expression) is not { } operation) return;
        IntoText(operation, expression, context);
        switch (operation)
        {
            case IInvocationOperation call:
                Call(call, expression, context);
                break;
            case IMethodReferenceOperation group:
                Runs(group.Method, expression, group.Instance?.Type, context);
                break;
            case IObjectCreationOperation { Constructor: { } constructor } creation:
                Hands(constructor, creation.Arguments, expression, context);
                break;
            case ICollectionExpressionOperation { ConstructMethod: { } constructed }:
                if (!Runs(constructed, expression, null, context)) Orders(constructed, [], expression, context);
                break;
            case IPropertyReferenceOperation { Property.IsIndexer: true } read:
                Orders(read.Property, read.Arguments, expression, context);
                break;
            case IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals } two
                when !IsNull(two.LeftOperand) && !IsNull(two.RightOperand):
                Compares(two.LeftOperand.Type, expression, context);
                break;
            case ITupleBinaryOperation two:
                Compares(two.LeftOperand.Type, expression, context);
                break;
            case IAwaitOperation awaited when context.SemanticHelper.AwaitInfo(expression) is { GetAwaiterMethod: { } awaiter } info:
                if (!Runs(awaiter, expression, awaited.Operation.Type, context) && info.GetResultMethod is { } result)
                    Runs(result, expression, awaiter.ReturnType, context);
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
    /// pattern of its own.</summary>
    internal static void Fence(SlicePatternSyntax slice, ConversionContext context)
    {
        if (slice.Pattern is not null && context.SemanticHelper.GetOperation(slice) is ISlicePatternOperation { SliceSymbol: { } taken } bound)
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
            Equal(Given(call.Arguments[0].Value).Type, equatable: false, at, context);
            return;
        }
        Hands(called, call.Arguments, at, context);
    }

    /// <summary>What code the build does not write does with what it is handed: it walks a sequence, orders values, and
    /// writes them as text. A method of the app's own does it in a body this asks in its turn.</summary>
    private static void Hands(IMethodSymbol called, IReadOnlyList<IArgumentOperation> arguments, SyntaxNode at, ConversionContext context)
    {
        if (called.Locations.Any(location => location.IsInSource)) return;
        if (!HandsItsSourceOn(called))
            foreach (var argument in arguments.Where(argument => IsSequence(argument.Parameter?.OriginalDefinition.Type)))
                Walks(Given(argument.Value), context);
        Orders(called, arguments, at, context);
        foreach (var (value, isFormatted) in TextOf(called, arguments)) AsText(value.Type, isFormatted, value.Syntax, context);
    }

    /// <summary>Whether <paramref name="called"/> answers the sequence it is handed, or one over it, and walks nothing.</summary>
    private static bool HandsItsSourceOn(IMethodSymbol called) =>
        called.Name is "AsEnumerable" or "AsReadOnly" or "TryGetNonEnumeratedCount";

    /// <summary>A parameter declared a sequence: one of .NET's interfaces over <c>IEnumerable</c>, which the code that takes
    /// it walks. The declaration decides, and not the type a call gives a <c>T</c>.</summary>
    private static bool IsSequence(ITypeSymbol? declared) =>
        declared is INamedTypeSymbol { TypeKind: TypeKind.Interface } face
        && (IsEnumerable(face) || face.AllInterfaces.Any(IsEnumerable));

    private static bool IsEnumerable(INamedTypeSymbol face) =>
        face.SpecialType == SpecialType.System_Collections_IEnumerable || face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T;

    private static void Walks(IOperation sequence, ConversionContext context)
    {
        if (!Told(sequence.Syntax, context)) IterableTwin.FenceEnumeration(sequence.Type, sequence.Syntax, context);
    }

    /// <summary>The <c>CompareTo</c>, or the comparer's <c>Compare</c>, that <paramref name="called"/> orders by. A sorted
    /// collection made with a comparer is refused for the comparer (<see cref="CollectionComparerExtensions"/>).</summary>
    private static void Orders(ISymbol called, IReadOnlyList<IArgumentOperation> arguments, SyntaxNode at, ConversionContext context)
    {
        if (ValueOrdering.OrderedBy(called) is not { } ordered) return;
        if (arguments.FirstOrDefault(argument => argument.ArgumentKind != ArgumentKind.DefaultValue && argument.Parameter?.Type.IsCollectionComparer() == true)
                is { } handed && Given(handed.Value) is { } comparer && !comparer.AsksForTheDefaultOrder())
        {
            if (called is not IMethodSymbol { MethodKind: MethodKind.Constructor }
                && ContractOf(comparer.Type, "System.Collections.Generic.IComparer`1", "Compare", context) is { } compare)
                Runs(compare, comparer.Syntax, comparer.Type, context);
            return;
        }
        Compares(ordered);

        void Compares(ITypeSymbol type)
        {
            var value = type.UnwrapNullable() ?? type;
            if (value is INamedTypeSymbol { IsTupleType: true } tuple)
                foreach (var element in tuple.TupleElements) Compares(element.Type);
            else
                // The default comparer asks the generic contract where the type takes it, and the other where it takes that one.
                foreach (var contract in new[] { "System.IComparable`1", "System.IComparable" })
                    if (ContractOf(value, contract, nameof(IComparable.CompareTo), context) is { } compareTo
                        && (Runs(compareTo, at, value, context) || !compareTo.ContainingType.IsGenericType || compareTo.ContainingType.TypeKind != TypeKind.Interface))
                        return;
        }
    }

    /// <summary>
    /// What <c>==</c> runs over two values of <paramref name="type"/>: the <c>Equals</c> of a record, whose <c>==</c> the
    /// compiler writes to ask it, and each element's own <c>==</c> for a tuple. An <c>==</c> the app wrote is a call of its
    /// own (<see cref="UserDefinedOperators"/>), and any other compares two references or two of .NET's values.
    /// </summary>
    private static void Compares(ITypeSymbol? type, SyntaxNode at, ConversionContext context)
    {
        switch (type.UnwrapNullable())
        {
            case INamedTypeSymbol { IsTupleType: true } tuple:
                foreach (var element in tuple.TupleElements) Compares(element.Type, at, context);
                break;
            case INamedTypeSymbol { IsRecord: true } record:
                Equal(record, equatable: true, at, context);
                break;
        }
    }

    private static void Equal(ITypeSymbol? type, bool equatable, SyntaxNode at, ConversionContext context)
    {
        if (!Told(at, context)) ElementEquality.Refuses(type, equatable, at, context);
    }

    /// <summary>A value a concatenation or an interpolation writes as text.</summary>
    private static void IntoText(IOperation value, SyntaxNode at, ConversionContext context)
    {
        var parent = value.Parent;
        if (parent is IConversionOperation { IsImplicit: true, OperatorMethod: null } boxing) (value, parent) = (boxing, boxing.Parent);
        var isFormatted = parent switch
        {
            IBinaryOperation { OperatorKind: BinaryOperatorKind.Add, OperatorMethod: null, Type.SpecialType: SpecialType.System_String } => false,
            ICompoundAssignmentOperation added when StringConversion.AddsText(added) && ReferenceEquals(added.Value, value) => false,
            IInterpolationOperation hole when ReferenceEquals(hole.Expression, value) => true,
            IArgumentOperation { Parent: IInvocationOperation { Parent: IInterpolatedStringAppendOperation, Instance.Type: { } handler } call } argument
                when ReferenceEquals(call.Arguments[0], argument) && !handler.Locations.Any(location => location.IsInSource) => true,
            _ => (bool?)null,
        };
        if (isFormatted is { } formatted) AsText(Given(value).Type, formatted, at, context);
    }

    /// <summary>The values .NET writes as text in <paramref name="called"/>, and whether it formats them, asking an
    /// <c>IFormattable</c> before <c>ToString()</c>.</summary>
    private static IEnumerable<(IOperation Value, bool IsFormatted)> TextOf(IMethodSymbol called, IReadOnlyList<IArgumentOperation> arguments)
    {
        bool? isFormatted = (called.ContainingType?.ToDisplayString(), called.Name) switch
        {
            ("string", nameof(string.Format)) or ("System.Text.StringBuilder", "AppendFormat") or ("System.Convert", nameof(Convert.ToString)) => true,
            ("string", nameof(string.Concat) or nameof(string.Join)) or ("System.Text.StringBuilder", "Append" or "AppendJoin" or "Insert") => false,
            _ => null,
        };
        if (isFormatted is not { } formatted) yield break;
        foreach (var value in arguments.SelectMany(argument => argument.Value is IArrayCreationOperation { IsImplicit: true, Initializer: { } given }
                     ? given.ElementValues
                     : argument.Value is ICollectionExpressionOperation { IsImplicit: true } spread ? spread.Elements : [argument.Value]))
            yield return (Given(value), formatted);
    }

    private static void AsText(ITypeSymbol? type, bool isFormatted, SyntaxNode at, ConversionContext context)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is null) return;
        if (isFormatted && ContractOf(value, "System.IFormattable", nameof(ToString), context) is { } format && Runs(format, at, value, context)) return;
        for (var declaring = value; declaring is not null; declaring = declaring.BaseType)
            if (declaring.GetMembers(nameof(ToString)).OfType<IMethodSymbol>().FirstOrDefault(method => method is { IsStatic: false, Parameters.Length: 0 }) is { } text)
            {
                // Object's is asked where a type declares the override (TwinOwnMembers), as in a call.
                if (declaring.SpecialType != SpecialType.System_Object) Runs(text, at, value, context);
                return;
            }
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

    /// <summary>The member of the contract <paramref name="metadataName"/> which <paramref name="type"/> answers it by: the
    /// contract's own for an interface or a type parameter that takes it, and for a type that does not take it and one derived
    /// from it may. Null for a sealed one that does not, and for <c>object</c> and a type parameter that says nothing of it,
    /// where any value may be, and most are no such type's.</summary>
    private static ISymbol? ContractOf(ITypeSymbol? type, string metadataName, string member, ConversionContext context)
    {
        if (type is null || (context.SemanticModel?.Compilation ?? context.ProjectCompilation)?.GetTypeByMetadataName(metadataName) is not { } contract) return null;
        var face = type.AllInterfaces.Prepend(type as INamedTypeSymbol).FirstOrDefault(taken => SymbolEqualityComparer.Default.Equals(taken?.OriginalDefinition, contract));
        if (face?.GetMembers(member).FirstOrDefault() is { } asked)
            return type.TypeKind is TypeKind.Interface or TypeKind.TypeParameter ? asked : type.FindImplementationForInterfaceMember(asked) ?? asked;
        return type is { TypeKind: TypeKind.Interface } or { IsSealed: false, TypeKind: TypeKind.Class, SpecialType: not SpecialType.System_Object }
            ? contract.GetMembers(member).FirstOrDefault()
            : null;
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
    private static IOperation Given(IOperation value)
    {
        while (value is IConversionOperation { IsImplicit: true, OperatorMethod: null } or IParenthesizedOperation)
            value = value is IConversionOperation conversion ? conversion.Operand : ((IParenthesizedOperation)value).Operand;
        return value;
    }

    private static bool IsNull(IOperation operand) => Given(operand).ConstantValue is { HasValue: true, Value: null };
}
