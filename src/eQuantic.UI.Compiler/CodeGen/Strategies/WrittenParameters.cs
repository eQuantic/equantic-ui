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
    /// <summary>A text generic code writes of <paramref name="Value"/>: of a value of a type parameter, or by a <c>ToString</c> of the app's,
    /// whether the value was told its text, and whether a format of digits is asked of the value itself.</summary>
    internal readonly record struct Text(ISymbol Of, IOperation Value, bool IsTold, bool IsFormatted);

    /// <summary>A value written as text, or each value of a sequence.</summary>
    private readonly record struct Written(ITypeSymbol Type, IOperation Value, bool IsFormatted = false, bool IsASequence = false);

    /// <summary>What a text is made of, and the type its value is held as where that value may be of others too.</summary>
    internal readonly record struct Part(ISymbol Of, INamedTypeSymbol? HeldAs);

    /// <summary>Why <paramref name="closed"/> cannot be closed as <paramref name="handed"/> says, or null where it can. What the code does
    /// is asked first, since what a type writes may be asked of the very type that closes it: <c>class Tone : Named&lt;Tone&gt;</c>.</summary>
    /// <param name="closed">What closes the type parameters.</param>
    /// <param name="handed">Each type parameter and what stands for it.</param>
    /// <param name="code">The code that is handed them.</param>
    /// <param name="use">How it is used: what is handed beside the type.</param>
    /// <param name="compilation">The app's compilation.</param>
    /// <param name="asking">The types whose own text is being asked already.</param>
    internal static string? Unwritten(ISymbol closed, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> handed, ISymbol code, HandedOver use, Compilation compilation,
        HashSet<ISymbol>? asking = null)
    {
        asking ??= new(SymbolEqualityComparer.Default);
        foreach (var (parameter, argument) in handed)
        {
            if (argument.MentionsTypeParameter()) continue;
            var does = GenericCode.With(parameter, code, use.Functions, compilation) & Does.Writes;
            if (argument.IsFloat()) does &= ~(Does.WritesFormattedTold | Does.WritesFormattedUntold);
            if (does == Does.Nothing) continue;
            var isUntold = use.IsUntold || (does & Does.WritesUntold) != Does.Nothing;
            if (!IsNeverTold(argument, compilation, asking) && (!isUntold || SaysItsText(argument, compilation, asking))) continue;
            return $"'{closed.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}' writes a '{GenericCode.Named(argument)}' as text through its type "
                + $"parameter '{parameter.Name}', and the browser carries no type arguments at run time: nothing there tells {Untold(argument)}. "
                + $"Hand it the text, or a 'Func<{parameter.Name}, string>' beside the value, and write what that answers.";
        }

        return null;
    }

    /// <summary>Why the text <paramref name="operation"/> writes is one the browser cannot, or null where it can: of an object whose own
    /// <c>ToString</c> writes its <c>T</c>, of a record that prints one, and of a <c>dynamic</c>. A record that goes into an <c>object</c> has
    /// its text written there by its type, which nothing says later, so one whose type can't is refused there.</summary>
    internal static string? Unwritten(IOperation? operation, Compilation compilation)
    {
        if (operation is { Type: { } from, Parent: IConversionOperation { OperatorMethod: null, Type: { } to } conversion } && from.UnwrapNullable() is INamedTypeSymbol { IsRecord: true } record
            && (to.SpecialType == SpecialType.System_Object || to.TypeKind is TypeKind.Interface or TypeKind.Dynamic) && ClosedRecords.PrintWhatTheirTypeSays(record)
            && Boxing.IsKept(from, to, conversion) && ClosedRecords.WhyUnwritten(record, compilation) is { } unwritten)
            return TextOf(record, unwritten);
        foreach (var written in At(operation))
        {
            if (written.Type.TypeKind == TypeKind.Dynamic)
            {
                if (written.IsASequence) continue;
                var held = written.Value;
                if (ToldValues.Sources(held).Select(source => source.Type).OfType<ITypeSymbol>().FirstOrDefault(type => IsNeverTold(type, compilation, new(SymbolEqualityComparer.Default))) is { } given)
                    return $"'{held.Syntax}' is a dynamic that holds a '{GenericCode.Named(given)}', and it is written as text here: nothing in the browser tells "
                        + $"{Untold(given)}. Declare it as '{GenericCode.Named(given)}', or write the text before it goes into the dynamic.";
                continue;
            }

            foreach (var part in PartsOf(written.Type, compilation))
                if ((part.Of is IMethodSymbol text ? GenericCode.Refused(text, GenericCode.ClosedBy(text), HandedOver.Nothing, compilation) : Unwritten(part, compilation, null)) is { } why)
                    return why;
        }

        return null;
    }

    private static string? Unwritten(Part part, Compilation compilation, HashSet<ISymbol>? asking) => part.Of switch
    {
        IMethodSymbol text => Unwritten(text, GenericCode.ClosedBy(text), text.OriginalDefinition, HandedOver.Nothing, compilation, asking),
        INamedTypeSymbol record when ClosedRecords.PrintWhatTheirTypeSays(record) => (part.HeldAs is { } heldAs && !SymbolEqualityComparer.Default.Equals(heldAs, record)
            ? $"Name the '{GenericCode.Named(record)}' where the text is written, which a '{GenericCode.Named(heldAs)}' may be, or write the text out."
            : ClosedRecords.WhyUnwritten(record, compilation)) is { } why ? TextOf(record, why) : null,
        _ => null,
    };

    private static string TextOf(INamedTypeSymbol record, string instead) =>
        $"The text of a '{GenericCode.Named(record)}' prints a value of its type parameter, and the browser carries no type arguments at run time: nothing in "
        + $"the object tells what type it was closed over. {instead}";

    /// <summary>Each text the generic code at <paramref name="node"/> writes that takes a type parameter to write.</summary>
    internal static IEnumerable<Text> TextsAt(SyntaxNode node, SemanticModel model, Compilation compilation)
    {
        if (node is not (InterpolatedStringExpressionSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression }
            or AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.AddAssignmentExpression } or InvocationExpressionSyntax or MemberAccessExpressionSyntax))
            yield break;
        foreach (var written in At(model.GetOperation(node)))
        {
            if (!written.Type.MentionsTypeParameter()) continue;
            var isTold = written.IsASequence ? ToldValues.AreTold(written.Value, compilation) : ToldValues.IsTold(written.Value, compilation);
            var isFormatted = written.IsFormatted && (written.Type.UnwrapNullable() ?? written.Type) is ITypeParameterSymbol;
            foreach (var part in PartsOf(written.Type, compilation)) yield return new Text(part.Of, written.Value, isTold, isFormatted);
        }
    }

    /// <summary>Whether the member of a type <paramref name="node"/> stands in runs only where code names it, which is asked there: any but
    /// a constructor, an initializer, a member that a base or an interface answers by and one C# calls with nothing naming it
    /// (<see cref="AreCalledUnnamed"/>). A <c>ToString</c> is asked where a text is written.</summary>
    internal static bool RunsWhereNamed(SyntaxNode node, SemanticModel model)
    {
        var member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (member is null or BaseFieldDeclarationSyntax or ConstructorDeclarationSyntax or BaseTypeDeclarationSyntax
            || member is PropertyDeclarationSyntax { Initializer: { } initializer } && initializer.Span.Contains(node.Span)
            || model.GetDeclaredSymbol(member) is not { } declared) return false;
        return declared is IMethodSymbol { Name: nameof(ToString), Parameters.IsEmpty: true }
            || !(declared.IsVirtual || declared.IsAbstract || declared.IsOverride || AreCalledUnnamed.Contains(declared.Name) || AnswersAnInterface(declared));
    }

    /// <summary>The members C# finds by their name alone: what a collection initializer adds by, what a loop walks, what takes a value apart,
    /// what an <c>await</c> and a range call.</summary>
    private static readonly HashSet<string> AreCalledUnnamed = ["Add", "GetEnumerator", "GetAsyncEnumerator", "MoveNext", "Current", "Deconstruct", "GetAwaiter", "GetResult", "Slice"];

    private static bool AnswersAnInterface(ISymbol member) => member.ContainingType is { TypeKind: not TypeKind.Interface } type
        && type.AllInterfaces.SelectMany(face => face.GetMembers())
            .Any(contract => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(contract), member));

    /// <summary>What the text of a value of <paramref name="type"/> is made of: the type parameters and the types whose values it writes, and
    /// each <c>ToString</c> or <c>PrintMembers</c> of the app's that writes one. A value held as a class or an interface of the app's may be of
    /// any that derives from it, whose text is another.</summary>
    internal static IReadOnlyList<Part> PartsOf(ITypeSymbol type, Compilation compilation)
    {
        var parts = new List<Part>();
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var inside = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        Add(type);
        return parts;

        void Add(ITypeSymbol of)
        {
            var value = of.UnwrapNullable() ?? of;
            if (value is not INamedTypeSymbol named) parts.Add(new Part(value, null));
            else if (!seen.Add(named)) return;
            else if (named.IsTupleType) foreach (var item in named.TupleElements) Add(item.Type);
            else if (BoundaryShape.IsPair(named)) foreach (var half in named.TypeArguments) Add(half);
            else if (named.IsAnonymousType) foreach (var member in named.GetMembers().OfType<IPropertySymbol>()) Add(member.Type);
            else if (!named.Locations.Any(location => location.IsInSource)) parts.Add(new Part(named, null));
            // A record that holds one of its own kind closed over more each time, `Node<List<T>>` in a `Node<T>`, says all there is of its
            // type parameters once each has been in each one's place.
            else if (inside.GetValueOrDefault(named.OriginalDefinition) <= named.Arity)
            {
                inside[named.OriginalDefinition] = inside.GetValueOrDefault(named.OriginalDefinition) + 1;
                var others = DerivedClasses.ClosedAs(named, compilation).ToList();
                foreach (var one in named.TypeKind == TypeKind.Interface && others.Count > 0 ? others : others.Prepend(named)) AddTextOf(one, others.Count > 0 ? named : null);
                inside[named.OriginalDefinition]--;
            }
        }

        void AddTextOf(INamedTypeSymbol named, INamedTypeSymbol? heldAs)
        {
            if (!named.IsRecord || !ClosedRecords.IsWrittenByCSharp(named))
            {
                IMethodSymbol? text = null;
                for (var at = named; text is null && at is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) }; at = at.BaseType) text = ClosedRecords.WrittenIn(at);
                parts.Add(new Part((ISymbol?)text ?? named, heldAs));
                return;
            }

            for (var at = named; at is { IsRecord: true }; at = at.BaseType)
            {
                if (OwnPrintMembers.DeclaredIn(at))
                {
                    parts.Add(new Part(OwnPrintMembers.CalledBy(at)!, heldAs));
                    break;
                }
                foreach (var member in RecordTypeEmitter.PrintedOwn(at)) Add(member.Type!);
            }
            parts.Add(new Part(named, heldAs));
        }
    }

    /// <summary>The values <paramref name="operation"/> writes as text.</summary>
    private static IEnumerable<Written> At(IOperation? operation) => operation switch
    {
        IInterpolatedStringOperation text => text.Parts.SelectMany(In),
        IInterpolatedStringHandlerCreationOperation { Content: IInterpolatedStringOperation text } => text.Parts.SelectMany(In),
        IBinaryOperation sum when StringConversion.AddsText(sum) => [.. Of(sum.LeftOperand), .. Of(sum.RightOperand)],
        ICompoundAssignmentOperation added when StringConversion.AddsText(added) => [.. Of(added.Target), .. Of(added.Value)],
        IMethodReferenceOperation { Method: { Name: nameof(ToString), Parameters.IsEmpty: true } method, Instance: { } on } when !IsOfTheApp(method) => Of(on),
        IInvocationOperation call => By(call),
        _ => [],
    };

    private static IEnumerable<Written> In(IInterpolatedStringContentOperation part) => part switch
    {
        IInterpolationOperation hole => Of(hole.Expression, IsOfDigits(hole.FormatString)),
        IInterpolatedStringAppendOperation { AppendCall: IInvocationOperation { TargetMethod.Name: "AppendFormatted", Arguments: [var hole, .. var rest] } } =>
            Of(hole.Value, rest.Any(argument => argument.Parameter?.Name == "format" && IsOfDigits(argument.Value))),
        _ => [],
    };

    private static IEnumerable<Written> By(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (method is { Name: nameof(ToString), IsStatic: false } && call.Instance is { } on)
            return IsOfTheApp(method) ? []
                : Of(on, call.Arguments.Any(argument => argument.Parameter?.Type.SpecialType == SpecialType.System_String && IsOfDigits(argument.Value)));
        if (!WritesItsArguments(method)) return [];
        // `string.Join(", ", values)` over a sequence of the parameter's writes each item it holds.
        if (method.TypeArguments is [var item] && call.Arguments.FirstOrDefault(argument => argument.Parameter?.OriginalDefinition.Type.MentionsTypeParameter() == true) is { } sequence)
            return sequence.Parameter!.OriginalDefinition.Type is ITypeParameterSymbol ? Of(sequence.Value) : [new Written(item, sequence.Value, IsASequence: true)];
        return call.Arguments.SelectMany(argument => argument.Value switch
        {
            IArrayCreationOperation { IsImplicit: true, Initializer.ElementValues: var values } => values.SelectMany(value => Of(value)),
            ICollectionExpressionOperation { IsImplicit: true, Elements: var values } => values.Where(value => value is not ISpreadOperation).SelectMany(value => Of(value)),
            var value when argument.Parameter?.Type.SpecialType == SpecialType.System_Object => Of(value),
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

    /// <summary>A value as it is written, out of the object, the interface or the base C# holds it as on the way. One a cast takes out of those
    /// is what the cast says it is. A null written as it is has no type, and no text.</summary>
    private static IEnumerable<Written> Of(IOperation value, bool isFormatted = false)
    {
        while (value is IParenthesizedOperation or IConversionOperation { OperatorMethod: null })
        {
            if (value is IConversionOperation converted && !(converted.GetConversion() is { IsImplicit: true } && converted.Type is { IsReferenceType: true } or { TypeKind: TypeKind.Dynamic })) break;
            var inner = value is IConversionOperation { Operand: var operand } ? operand : ((IParenthesizedOperation)value).Operand;
            if (inner.Type is null) break;
            value = inner;
        }
        return value.Type is { } type ? [new Written(type, value, isFormatted)] : [];
    }

    /// <summary>Whether a format is a constant one a float answers by its digits, all of which a double holds: <c>N2</c>, <c>F1</c>, <c>P</c>. A
    /// <c>R</c>, a <c>G9</c> and one of the app's own (<c>0.##</c>) write as many as the type has.</summary>
    private static bool IsOfDigits(IOperation? format) =>
        format is { ConstantValue: { HasValue: true, Value: string { Length: > 0 } text } } && "NFCPEnfcpe".Contains(text[0]) && text.Skip(1).All(char.IsAsciiDigit);

    /// <summary>Whether the browser's value of the type writes, by itself, what .NET writes for it.</summary>
    private static bool SaysItsText(ITypeSymbol type, Compilation compilation, HashSet<ISymbol> asking)
    {
        var value = type.UnwrapNullable() ?? type;
        return value switch
        {
            INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.All(item => SaysItsText(item.Type, compilation, asking)),
            INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments.All(half => SaysItsText(half, compilation, asking)),
            _ => !IsNeverTold(value, compilation, asking) && !StringConversion.ReachesTheFormatterAsText(value),
        };
    }

    /// <summary>Whether nothing tells the text of a value of the type, even where code that knows it hands it to a <c>T</c>: a value that has
    /// no place to keep it, and an object whose own text the browser cannot write.</summary>
    /// <param name="type">The type.</param>
    /// <param name="compilation">The app's compilation.</param>
    /// <param name="asking">The types this is being asked of already, whose answer says nothing of itself.</param>
    private static bool IsNeverTold(ITypeSymbol type, Compilation compilation, HashSet<ISymbol> asking)
    {
        var value = type.UnwrapNullable() ?? type;
        if (SaysNothingOfIt(value)) return true;
        if (value is not INamedTypeSymbol named || value.MentionsTypeParameter() || !asking.Add(value)) return false;
        var isNever = PartsOf(named, compilation).Any(part => Unwritten(part, compilation, asking) is not null);
        asking.Remove(value);
        return isNever;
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
