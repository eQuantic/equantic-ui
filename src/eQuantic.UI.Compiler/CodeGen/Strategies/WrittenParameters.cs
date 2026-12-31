using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The type parameters whose values generic code writes as text, and the types that may stand for one (#3365).
/// <para>
/// JavaScript is handed no type argument, so a value held as a <c>T</c> writes what it shows it is: a number, a text, a date, an object
/// by its own <c>toString</c>. An enum's member is its name in camel case here and a float is a double, and nothing inside the generic
/// code tells them from a text and a double. A list, a tuple that holds a float and a delegate are told their text where they are handed
/// to a <c>T</c> as a value, and by nothing where a function answers one or a sequence holds it (<see cref="ToldValues"/>). So the code
/// that closes the parameter over one is refused where the generic code writes it, and nowhere else.
/// </para>
/// </summary>
internal static class WrittenParameters
{
    /// <summary>A text generic code writes: of a value of a type parameter, or by a <c>ToString</c> of the app's, whether the value was told
    /// its text, and whether a format is asked of it.</summary>
    internal readonly record struct Text(ISymbol Of, bool IsTold, bool IsFormatted);

    /// <summary>A value written as text, where one is named: what a sequence holds is not.</summary>
    private readonly record struct Written(ITypeSymbol Type, IOperation? Value, bool IsFormatted = false);

    /// <summary>Why <paramref name="closed"/> cannot be closed as <paramref name="handed"/> says, or null where it can.</summary>
    internal static string? Unwritten(ISymbol closed, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> handed, ISymbol code, Compilation compilation)
    {
        foreach (var (parameter, argument) in handed)
        {
            if (argument.MentionsTypeParameter() || SaysItsText(argument, compilation)) continue;
            var does = GenericCode.With(parameter, code, compilation) & Does.Writes;
            if (!argument.IsFloat() && does.HasFlag(Does.WritesFormatted) && IsNeverTold(argument, compilation)) does |= Does.WritesOneTold;
            if (!does.HasFlag(Does.WritesOneUntold) && !(does.HasFlag(Does.WritesOneTold) && IsNeverTold(argument, compilation))) continue;
            return $"'{closed.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}' writes a '{GenericCode.Named(argument)}' as text through its type "
                + $"parameter '{parameter.Name}', and the browser carries no type arguments at run time: nothing there tells {Untold(argument)}. "
                + $"Hand it the text, or take a 'Func<{parameter.Name}, string>' beside the value and write what that answers.";
        }

        return null;
    }

    /// <summary>Why the text <paramref name="operation"/> writes is one the browser cannot, or null where it can: of an object whose own
    /// <c>ToString</c> writes its <c>T</c>, of a record that prints one, and of a <c>dynamic</c>.</summary>
    internal static string? Unwritten(IOperation? operation, Compilation compilation)
    {
        foreach (var written in At(operation))
        {
            if (written.Type.TypeKind == TypeKind.Dynamic && written.Value is { } held)
            {
                if (ToldValues.Sources(held).Select(source => source.Type).OfType<ITypeSymbol>().FirstOrDefault(type => IsNeverTold(type, compilation)) is { } given)
                    return $"'{held.Syntax}' is a dynamic that holds a '{GenericCode.Named(given)}', and it is written as text here: nothing in the browser tells "
                        + $"{Untold(given)}. Declare it as '{GenericCode.Named(given)}', or write the text before it goes into the dynamic.";
                continue;
            }

            foreach (var part in PartsOf(written.Type))
                if (Unwritten(part, compilation) is { } why) return why;
        }

        return null;
    }

    private static string? Unwritten(ISymbol part, Compilation compilation) => part switch
    {
        IMethodSymbol text => GenericCode.Refused(text, GenericCode.ClosedBy(text), compilation),
        INamedTypeSymbol record when ClosedRecords.PrintWhatTheirTypeSays(record) && !ClosedRecords.IsExact(record, compilation) =>
            $"The text of a '{GenericCode.Named(record)}' prints a value of its type parameter, and the browser carries no type arguments at run time: nothing in "
            + "the object tells what type it was closed over. Seal the record, whose text is then written by the type named here, or write the text out.",
        _ => null,
    };

    /// <summary>Each text the generic code at <paramref name="node"/> writes that takes a type parameter to write.</summary>
    internal static IEnumerable<Text> TextsAt(SyntaxNode node, SemanticModel model, Compilation compilation)
    {
        if (node is not (InterpolatedStringExpressionSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression }
            or AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.AddAssignmentExpression } or InvocationExpressionSyntax or MemberAccessExpressionSyntax))
            yield break;
        foreach (var written in At(model.GetOperation(node)))
        {
            if (!written.Type.MentionsTypeParameter()) continue;
            var isTold = written.Value is { } value && ToldValues.IsTold(value, compilation);
            foreach (var part in PartsOf(written.Type)) yield return new Text(part, isTold, written.IsFormatted);
        }
    }

    /// <summary>Whether the member of a type <paramref name="node"/> stands in runs only where code names it, which is asked there: any but
    /// a constructor, an initializer and a member that a base or an interface answers by. A <c>ToString</c> is asked where a text is
    /// written.</summary>
    internal static bool RunsWhereNamed(SyntaxNode node, SemanticModel model)
    {
        var member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (member is null or BaseFieldDeclarationSyntax or ConstructorDeclarationSyntax or BaseTypeDeclarationSyntax
            || member is PropertyDeclarationSyntax { Initializer: { } initializer } && initializer.Span.Contains(node.Span)
            || model.GetDeclaredSymbol(member) is not { } declared) return false;
        return declared is IMethodSymbol { Name: nameof(ToString), Parameters.IsEmpty: true }
            || !(declared.IsVirtual || declared.IsAbstract || declared.IsOverride || AnswersAnInterface(declared));
    }

    private static bool AnswersAnInterface(ISymbol member) => member.ContainingType is { TypeKind: not TypeKind.Interface } type
        && type.AllInterfaces.SelectMany(face => face.GetMembers())
            .Any(contract => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(contract), member));

    /// <summary>What the text of a value of <paramref name="type"/> is made of: the type parameters and the types whose values it writes, and
    /// each <c>ToString</c> or <c>PrintMembers</c> of the app's that writes one.</summary>
    internal static IEnumerable<ISymbol> PartsOf(ITypeSymbol type) => PartsOf(type, new(SymbolEqualityComparer.Default));

    private static IEnumerable<ISymbol> PartsOf(ITypeSymbol type, HashSet<ISymbol> seen)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is not INamedTypeSymbol named) return [value];
        if (!seen.Add(named)) return [];
        if (named.IsTupleType) return named.TupleElements.SelectMany(item => PartsOf(item.Type, seen));
        if (BoundaryShape.IsPair(named)) return named.TypeArguments.SelectMany(half => PartsOf(half, seen));
        if (named.IsAnonymousType) return named.GetMembers().OfType<IPropertySymbol>().SelectMany(member => PartsOf(member.Type, seen));
        if (!named.Locations.Any(location => location.IsInSource)) return [named];
        for (var at = named; at is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) }; at = at.BaseType)
            if (at.GetMembers(nameof(ToString)).OfType<IMethodSymbol>().FirstOrDefault(method => method is { IsStatic: false, IsImplicitlyDeclared: false, Parameters.IsEmpty: true }) is { } text)
                return [text];
        if (!named.IsRecord) return [named];
        return OwnPrintMembers.CalledBy(named) is { } prints ? [prints]
            : ClosedRecords.Members(named).SelectMany(member => PartsOf(member.Type, seen)).Append(named);
    }

    /// <summary>The values <paramref name="operation"/> writes as text.</summary>
    private static IEnumerable<Written> At(IOperation? operation) => operation switch
    {
        IInterpolatedStringOperation text => text.Parts.SelectMany(In),
        IInterpolatedStringHandlerCreationOperation { Content: IInterpolatedStringOperation text } => text.Parts.SelectMany(In),
        IBinaryOperation sum when StringConversion.AddsText(sum) => [Of(sum.LeftOperand), Of(sum.RightOperand)],
        ICompoundAssignmentOperation added when StringConversion.AddsText(added) => [Of(added.Value)],
        IMethodReferenceOperation { Method: { Name: nameof(ToString), Parameters.IsEmpty: true } method, Instance: { } on } when !IsOfTheApp(method) => [Of(on)],
        IInvocationOperation call => By(call),
        _ => [],
    };

    private static IEnumerable<Written> In(IInterpolatedStringContentOperation part) => part switch
    {
        IInterpolationOperation hole => [Of(hole.Expression) with { IsFormatted = !IsGeneral(hole.FormatString) }],
        IInterpolatedStringAppendOperation { AppendCall: IInvocationOperation { TargetMethod.Name: "AppendFormatted", Arguments: [var hole, .. var rest] } } =>
            [Of(hole.Value) with { IsFormatted = rest.Any(argument => argument.Parameter?.Name == "format" && !IsGeneral(argument.Value)) }],
        _ => [],
    };

    private static IEnumerable<Written> By(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (method is { Name: nameof(ToString), IsStatic: false } && call.Instance is { } on)
            return IsOfTheApp(method) ? []
                : [Of(on) with { IsFormatted = call.Arguments.Any(argument => argument.Parameter?.Type.SpecialType == SpecialType.System_String && !IsGeneral(argument.Value)) }];
        if (!WritesItsArguments(method)) return [];
        // `string.Join(", ", values)` over a sequence of the parameter's writes each item it holds.
        if (method.TypeArguments is [var item]) return [new Written(item, null)];
        return call.Arguments.SelectMany(argument => argument.Value switch
        {
            IArrayCreationOperation { IsImplicit: true, Initializer.ElementValues: var values } => values.Select(Of),
            ICollectionExpressionOperation { IsImplicit: true, Elements: var values } => values.Where(value => value is not ISpreadOperation).Select(Of),
            var value when argument.Parameter?.Type.SpecialType == SpecialType.System_Object => [Of(value)],
            _ => (IEnumerable<Written>)[],
        });
    }

    /// <summary>Whether a method of .NET's writes the objects it is handed as text.</summary>
    private static bool WritesItsArguments(IMethodSymbol method) => method.ContainingType.ToDisplayString() switch
    {
        "string" => method.Name is nameof(string.Concat) or nameof(string.Format) or nameof(string.Join),
        "System.Text.StringBuilder" => method.Name is "Append" or "AppendFormat" or "AppendJoin" or "Insert",
        "System.Convert" => method.Name == nameof(ToString),
        "System.Console" or "System.IO.TextWriter" or "System.IO.StringWriter" or "System.Diagnostics.Debug" or "System.Diagnostics.Trace" =>
            method.Name is "Write" or "WriteLine",
        _ => false,
    };

    /// <summary>Whether a <c>ToString</c> is one the app wrote, which is asked by its name. The one C# writes for a record is not.</summary>
    private static bool IsOfTheApp(IMethodSymbol method) => !method.IsImplicitlyDeclared && method.Locations.Any(location => location.IsInSource);

    /// <summary>A value as it is written, out of the object or the interface C# holds it as on the way.</summary>
    private static Written Of(IOperation value)
    {
        while (value is IParenthesizedOperation or IConversionOperation { OperatorMethod: null })
        {
            if (value is IConversionOperation converted && !(converted.Type is { IsReferenceType: true } or { TypeKind: TypeKind.Dynamic })) break;
            var inner = value is IConversionOperation { Operand: var operand } ? operand : ((IParenthesizedOperation)value).Operand;
            if (inner.Type is null) break;
            value = inner;
        }
        return new Written(value.Type!, value);
    }

    private static bool IsGeneral(IOperation? format) =>
        format is null || format.ConstantValue is { HasValue: true, Value: null or "" or "G" or "g" };

    /// <summary>Whether the browser's value of the type writes, by itself, what .NET writes for it.</summary>
    private static bool SaysItsText(ITypeSymbol type, Compilation compilation)
    {
        var value = type.UnwrapNullable() ?? type;
        return value switch
        {
            INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.All(item => SaysItsText(item.Type, compilation)),
            INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments.All(half => SaysItsText(half, compilation)),
            _ => !IsNeverTold(value, compilation) && !StringConversion.ReachesTheFormatterAsText(value),
        };
    }

    /// <summary>Whether nothing tells the text of a value of the type, even where code that knows it hands it to a <c>T</c>: a value that has
    /// no place to keep it, and an object whose own text the browser cannot write.</summary>
    internal static bool IsNeverTold(ITypeSymbol type, Compilation compilation)
    {
        var value = type.UnwrapNullable() ?? type;
        return SaysNothingOfIt(value)
            || value is INamedTypeSymbol named && !value.MentionsTypeParameter() && PartsOf(named).Any(part => Unwritten(part, compilation) is not null);
    }

    /// <summary>Whether a value of the type looks like one of another here, whose text it would write.</summary>
    internal static bool SaysNothingOfIt(ITypeSymbol value) => value.TypeKind == TypeKind.Enum || value.IsFloat() || IsJson(value);

    private static bool IsFloat(this ITypeSymbol type) => (type.UnwrapNullable() ?? type).SpecialType == SpecialType.System_Single;

    private static bool IsJson(ITypeSymbol type) => type.IsNamed("System.Text.Json.Nodes.JsonNode") || type.IsNamed("System.Text.Json.Nodes.JsonValue");

    /// <summary>What nothing in the browser tells of a value of the type.</summary>
    private static string Untold(ITypeSymbol type) => (type.UnwrapNullable() ?? type) switch
    {
        { TypeKind: TypeKind.Enum } => "an enum's member, held as its name in camel case or as its number, from a text or a number",
        var value when value.IsFloat() => "a float, held as a double, from a double",
        var value when IsJson(value) => "a JSON value, held as what it is, from a value of that type",
        INamedTypeSymbol { IsTupleType: true } => "what each of its items is",
        _ => $"that it is a '{GenericCode.Named(type)}'",
    };
}
