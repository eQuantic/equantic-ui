using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// Strategy for static String methods.
/// Handles:
/// - String.IsNullOrEmpty(s) -> !s
/// - String.IsNullOrWhiteSpace(s) -> (!$eq.text.hasNonWhiteSpace(s)), .NET's white space
/// - String.Join(sep, val) -> val.join(sep)
/// - String.Format(fmt, args) -> fmt.replace... (Simplified)
/// </summary>
public class StringStaticStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        // `string.Empty` — the static PROPERTY (no invocation): the empty string literal.
        if (node is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty" } property
            && property.Expression.ToString() is "string" or "String" or "System.String")
            return true;
        // The same field reached bare through `using static System.String;`, which read `String.empty` (#485).
        if (node is IdentifierNameSyntax { Identifier.ValueText: "Empty" } bare && bare.StandsAlone()
            && context.SemanticHelper.GetSymbol(bare) is IFieldSymbol { IsStatic: true, ContainingType.SpecialType: SpecialType.System_String })
            return true;

        if (node is not InvocationExpressionSyntax invocation) return false;

        string methodName;
        if (invocation.Expression is MemberAccessExpressionSyntax methodAccess)
        {
            methodName = methodAccess.Name.Identifier.ValueText;
            // The receiver must BE System.String — a user type merely named String must not route here.
            if (!context.ReceiverIsType(methodAccess.Expression,
                    named => named.SpecialType == SpecialType.System_String,
                    "String", "string", "System.String"))
                return false;
        }
        // A bare `Join(",", parts)` through `using static System.String;` calls the same method,
        // by the symbol the model binds (#485).
        else if (invocation.Expression is SimpleNameSyntax simple
                 && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol
                     { IsStatic: true, ContainingType.SpecialType: SpecialType.System_String })
            methodName = simple.Identifier.ValueText;
        else
            return false;

        return methodName switch
        {
            "IsNullOrEmpty" => true,
            "IsNullOrWhiteSpace" => true,
            "Join" => true,
            "Concat" => true,
            "Format" => true,
            "Compare" => true,
            "Equals" => true,
            _ => false
        };
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        if (node is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty" } or IdentifierNameSyntax { Identifier.ValueText: "Empty" })
            return "''";

        var invocation = (InvocationExpressionSyntax)node;
        var methodName = invocation.Expression is MemberAccessExpressionSyntax memberAccess
            ? memberAccess.Name.Identifier.ValueText
            : ((SimpleNameSyntax)invocation.Expression).Identifier.ValueText;
        var args = invocation.ArgumentList.Arguments;

        if (methodName == "IsNullOrEmpty")
        {
            var target = context.Converter.ConvertExpression(args[0].Expression);
            return $"!{target}";
        }
        
        if (methodName == "IsNullOrWhiteSpace")
        {
            var target = context.Converter.ConvertExpression(args[0].Expression);
            // .NET's white space, and the argument read once: `!x || !x.trim()` read it twice and
            // trimmed with JavaScript's set, which leaves U+0085 and takes U+FEFF. The negation of a
            // one-sided predicate, so that past a false answer TypeScript knows a string, as C# does.
            context.UsedHelpers.Add(Eq.Import);
            return $"(!{Eq.HasNonWhiteSpace}({target}))";
        }
        
        if (methodName == "Join")
        {
            if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol
                {
                    Parameters: [_, _, { Type.SpecialType: SpecialType.System_Int32 }, { Type.SpecialType: SpecialType.System_Int32 }],
                } range)
            {
                return Call($"{Eq.StringJoinRange}({{0}}, {{1}}, {{2}}, {{3}})", invocation, range, context);
            }
            if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol join)
                return JoinCall(invocation, join, context);

            // No model to say which overload or what the values are: the runtime reads any sequence,
            // which only an array could be handed to `join` as (#429), and the values a params array
            // takes one by one, a literal among them, are an array of them.
            context.UsedHelpers.Add(Eq.Import);
            var separator = context.Converter.ConvertExpression(args[0].Expression);
            var values = args.Count == 2 && args[1].Expression is not LiteralExpressionSyntax
                ? context.Converter.ConvertExpression(args[1].Expression)
                : "[" + string.Join(", ", args.Skip(1).Select(argument => context.Converter.ConvertExpression(argument.Expression))) + "]";
            return $"{Eq.StringJoin}({separator}, {values})";
        }
        
        if (methodName == "Concat")
        {
            if (args.Count == 0) return "''";
            if (args.Count == 1 && context.SemanticHelper.GetOperation(invocation) is IInvocationOperation { Arguments: [var only] } concat)
                return ConcatOfOne(invocation, concat.TargetMethod, only, context);
            // string.Concat(a, b, c) -> a + b + c
            // But if it's an array, use join
            if (args.Count == 1)
            {
                var arg = context.Converter.ConvertExpression(args[0].Expression);
                return $"[...{arg}].join('')";
            }
            return ConcatCall(invocation, context);
        }

        if (methodName == "Format")
            return FormatCall((InvocationExpressionSyntax)node, args, context);

        if (methodName == "Compare")
        {
            if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol compare)
                return CompareCall(invocation, compare, context);
            if (args.Count < 2) return "0";
            // string.Compare(a, b) -> a.localeCompare(b)
            var first = context.Converter.ConvertExpression(args[0].Expression);
            var second = context.Converter.ConvertExpression(args[1].Expression);
            return $"{first}.localeCompare({second})";
        }

        if (methodName == "Equals")
        {
            // With a comparison, by the one the call passes, which is a value like any other: read
            // from its SPELLING, a comparison held in a variable was ordinal, and a null threw.
            if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Parameters: [_, _, var comparisonType] } equals
                && comparisonType.Type.IsNamed("System.StringComparison"))
            {
                return Call($"{Eq.StringEquals}({{0}}, {{1}}, {{2}})", invocation, equals, context);
            }
            if (args.Count < 2) return "false";
            // string.Equals(a, b) -> a === b
            // string.Equals(a, b, StringComparison.OrdinalIgnoreCase) -> a.toLowerCase() === b.toLowerCase()
            var first = context.Converter.ConvertExpression(args[0].Expression);
            var second = context.Converter.ConvertExpression(args[1].Expression);

            if (args.Count >= 3)
            {
                var comparison = args[2].Expression.ToString();
                if (comparison.Contains("IgnoreCase"))
                    return $"({first}.toLowerCase() === {second}.toLowerCase())";
            }
            return $"({first} === {second})";
        }

        return context.Unhandled(node, "static String");
    }

    public int Priority => 20;

    /// <summary>
    /// The EQ2100/EQ2101 gate over a resx template (docs/I18N-PLAN.md D7/D11).
    ///
    /// EQ2100 is about THIS call: the template must be a valid composite format whose specifiers
    /// the browser can reproduce exactly (<see cref="Services.FormatSubset"/>), and it must not ask
    /// for an argument the call does not pass.
    ///
    /// EQ2101 is about the TRANSLATIONS: every culture's resx is checked against the neutral one,
    /// because a pt-BR string that says {2} where the neutral says {0}/{1} is a crash a Brazilian
    /// visitor finds, on a page nobody tested — the build machine is where that belongs.
    /// </summary>
    /// <summary>
    /// <c>string.Format</c>, its arguments bound by the method C# chose (#377): the provider, the
    /// template and the values, a params array handed whole as it is, and the ones a call lists packed into one.
    /// The provider never reaches the browser, where <c>CultureInfo</c> does not exist: taken for the
    /// template, it made the page throw "CultureInfo is not defined". The invariant culture formats
    /// invariantly, the current culture as a call with none does, and any other is EQ2108, the
    /// policy <c>ToString</c> has. A float value is boxed with its kind, as C# boxes it into the
    /// object it is passed as, so the formatter writes a float's own digits (#378).
    /// <paramref name="noArray"/> is what a null params array stands for, where the method takes one: the
    /// console's, which writes its holes as nothing. <c>string.Format</c> refuses it. <paramref name="isAppended"/> answers what a
    /// builder's <c>appendFormat</c> is handed in place of the call: the template, its values in one array and whether the culture is
    /// the invariant one.
    /// </summary>
    internal static string FormatCall(InvocationExpressionSyntax node, SeparatedSyntaxList<ArgumentSyntax> args,
        ConversionContext context, string? noArray = null, bool isAppended = false)
    {
        // The call as a refusal names it: the console's and a builder's come here too.
        string called = context.SemanticHelper.GetSymbol(node) is IMethodSymbol { ContainingType: var writer, Name: var name }
            ? $"{(writer.SpecialType == SpecialType.System_String ? "string" : writer.Name)}.{name}"
            : node.Expression.ToString();
        ExpressionSyntax? provider = null, template = null;
        // Each value with the slot it binds to, for the order the call PASSES them in, and every
        // argument in the order it was WRITTEN, which is the order C# evaluates them. A named
        // argument makes the two differ: `format: t, arg1: b, arg0: a` passes a, then b, and
        // evaluates t, b, a.
        // A value can be a SPREAD, `..xs` in a collection expression, whose elements the call receives.
        var values = new List<(int Slot, ExpressionSyntax Value, bool Spread)>();
        // The params array handed whole, which the formatter takes as the array it is: spread, a null one was
        // JavaScript's TypeError where .NET refuses it by name (#2852).
        var handed = false;
        var written = new List<ExpressionSyntax>();
        if (context.SemanticHelper.GetSymbol(node) is IMethodSymbol { Parameters.Length: > 0 } method)
        {
            var last = method.Parameters[^1];
            for (var i = 0; i < args.Count; i++)
            {
                var named = args[i].NameColon?.Name.Identifier.ValueText;
                var parameter = named is not null
                    ? method.Parameters.FirstOrDefault(p => p.Name == named)
                    : i < method.Parameters.Length - 1 ? method.Parameters[i] : last;
                if (parameter is null) continue;
                if (parameter.Type is { Name: "IFormatProvider", ContainingNamespace.Name: "System" })
                {
                    provider = args[i].Expression;
                    continue;
                }
                written.Add(args[i].Expression);
                if (parameter.Name == "format") template = args[i].Expression;
                else values.Add((parameter.Ordinal, args[i].Expression, false));
            }
            // A params array passed as the array itself: its elements are the values. The bound call
            // says which form C# chose, so a covariant `string[]` and a collection expression are
            // the array too, where comparing the argument's type with the parameter's saw only an
            // exact `object[]` and formatted the others as one value.
            var whole = context.SemanticHelper.GetOperation(node) is IInvocationOperation invocation
                && invocation.Arguments.Any(argument =>
                    argument.Parameter is { IsParams: true } && argument.ArgumentKind == ArgumentKind.Explicit);
            // An array WRITTEN IN PLACE is its elements: they are the values, each boxed as C#
            // boxes it into the array, so a float in `new object[] { 0.1f }` keeps its own digits,
            // and a collection's spread element stays a spread. They take the array's place in the
            // written order, where the array ran them. Any other array is handed as it is.
            if (whole && ElementsOf(values[0].Value) is { } elements)
            {
                var at = written.IndexOf(values[0].Value);
                written.RemoveAt(at);
                written.InsertRange(at, elements.Select(element => element.Value));
                var slot = values[0].Slot;
                values = elements.Select(element => (slot, element.Value, element.Spread)).ToList();
            }
            else
            {
                handed = whole;
            }
            if (template is null || context.SemanticHelper.GetType(template) is not { SpecialType: SpecialType.System_String })
                return context.Unhandled(node, $"{called} over a CompositeFormat");
        }
        else
        {
            // No model binds the call, so a slot is known only by what the spelling PROVES: text in
            // first place is the template, and a named culture or a null there is the provider, the
            // template after it. Anything else in first place could be either, since
            // `string.Format(format, x)` and `string.Format(provider, "", x)` read the same, and a
            // named argument could be any slot. Those are a build error rather than a guessed
            // overload: taken for the template, a provider put `CultureInfo` in the browser, or had
            // `replace` called on it.
            if (args.Any(argument => argument.NameColon is not null))
                return context.Unhandled(node, $"{called} with a named argument, which no model places");
            var first = args[0].Expression;
            var skip = 0;
            if (args.Count >= 2 && (NamedCulture.IsInvariant(first, context) || NamedCulture.IsCurrent(first, context)))
            {
                provider = first;
                skip = 1;
            }
            else if (args.Count >= 2 && !HoldsText(first))
            {
                return context.Unhandled(node, $"{called} whose first argument no model can place");
            }
            template = args[skip].Expression;
            written.Add(template);
            var rest = args.Skip(skip + 1).Select(argument => argument.Expression).ToList();
            // One array written in place is the params array in its normal form when the spelling
            // proves it can be: an `object[]` or a `string[]` (covariant) creation, or a collection
            // expression, which only the params parameter takes. Its elements are the values then.
            // Any other array's element type is the model's to say, and a guess is a build error.
            if (rest.Count == 1 && ProvesParamsArray(rest[0]) && ElementsOf(rest[0]) is { } spelled)
            {
                written.AddRange(spelled.Select(element => element.Value));
                values.AddRange(spelled.Select(element => (0, element.Value, element.Spread)));
            }
            else if (rest.Count == 1 && Bare(rest[0]) is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax)
            {
                return context.Unhandled(node, $"{called} over an array whose element type no model can say");
            }
            else
            {
                written.AddRange(rest);
                values.AddRange(rest.Select((value, slot) => (slot, value, false)));
            }
        }

        var invariant = false;
        if (provider is not null)
        {
            if (NamedCulture.IsInvariant(provider, context)) invariant = true;
            else if (!NamedCulture.IsCurrent(provider, context))
            {
                context.Report(node, ConversionSeverity.Error, "EQ2108",
                    "Only CultureInfo.InvariantCulture and CultureInfo.CurrentCulture cross to JavaScript. "
                    + "Format with one of them, or with no provider to follow the app's culture.");
                return "''";
            }
        }

        // Track L D11/EQ2100: when the TEMPLATE is a resx accessor it is per-culture DATA —
        // validated here, at build, against the neutral resx, because a format that will not
        // survive the trip to the browser must be a compile error, never a runtime surprise.
        if (context.SemanticHelper.GetSymbol(template) is IPropertySymbol templateProperty
            && Services.ResourceClasses.IsResourceAccessor(templateProperty))
        {
            ValidateResourceTemplate(node, handed || values.Any(value => value.Spread) ? int.MaxValue : values.Count, templateProperty, context);
        }

        // Route to the runtime helper, which substitutes {i}/{i,width}/{i:spec} (the spec through the
        // same formatter the interpolation path uses, so `{0:F2}` works) and unescapes {{/}}.
        context.UsedHelpers.Add(Eq.Import);
        var passed = values.OrderBy(value => value.Slot).ToList();
        // A number is boxed with its kind wherever its static type says what it is: an argument, an
        // element written in place, and each element of a spread collection. With no specifier in the
        // template, a value's text needs the kind of every number but a double, as an interpolation
        // hole's does (FormatKind.OfText): a float writes its own digits, and an integer no sign on a
        // zero. Where the template writes a specifier, a double says so too: an integer rounds a
        // formatted half away from zero where a double rounds it to even (#393), and only an integer
        // takes D, X and B, at its type's width (#445, #455). A tuple and an anonymous object go as their
        // text, which only the static type can write and which a specifier leaves as it is (#762).
        var specified = MayWriteASpecifier(template, context);
        // The call that boxes one value of the type, or null where the value goes as it is: a Guid as it is but
        // where the template may write a specifier, which only its box can answer (#3339).
        Func<string, string>? BoxOf(ITypeSymbol? type) =>
            (specified ? FormatKind.Of(type) : FormatKind.OfText(type)) is { } kind
                ? text => $"{Eq.AsNumber}({text}, '{kind}')"
                : specified && Boxing.IsAGuid(type)
                    ? text => JsExprWriter.Write(Boxing.Box(type!, JsExpr.Opaque(text), context))
                    : null;
        string Passed((int Slot, ExpressionSyntax Value, bool Spread) value, string text) =>
            handed ? noArray is null ? text : $"({text}) ?? {noArray}"
            : value.Spread
                ? BoxOf(ElementTypeOf(context.SemanticHelper.GetType(value.Value))) is { } spreadBox
                    ? $"...Array.from({text}, ($value) => {spreadBox("$value")})"
                    : $"...{text}"
                : Written(Boxed(value.Value, context), text);
        // A value written in place: as its text where only its type can write that, boxed with its kind
        // where it is a number, and as it is otherwise.
        string Written(ITypeSymbol? boxed, string text) =>
            StringConversion.ReachesTheFormatterAsText(boxed)
                ? JsExprWriter.Write(StringConversion.Of(boxed!, JsExpr.Opaque(text), context))
                : BoxOf(boxed) is { } box
                    ? box(text)
                    : text;

        string Call(IEnumerable<string> arguments) => isAppended ? Appended([.. arguments]) : handed
            ? $"{Eq.StringFormatArray}({string.Join(", ", invariant ? arguments.Append("true") : arguments)})"
            : $"{(invariant ? Eq.StringFormatInvariant : Eq.StringFormat)}({string.Join(", ", arguments)})";

        string Appended(List<string> arguments) => string.Join(", ", new[]
        {
            arguments[0], handed ? arguments[1] : $"[{string.Join(", ", arguments.Skip(1))}]", invariant ? "true" : null,
        }.OfType<string>());

        // In the written order, the call is text as it always was. Out of it, the parts are the
        // arguments in the order C# evaluates them and the call names them where it passes them:
        // the template writer binds every part that could be observed, so each runs where C# runs it.
        var passedOrder = passed.Select(value => value.Value).Prepend(template).ToList();
        if (passedOrder.SequenceEqual(written))
        {
            var rest = passed.Select(value => Passed(value, context.Converter.ConvertExpression(value.Value))).ToList();
            return Call(rest.Prepend(context.Converter.ConvertExpression(template)));
        }
        if (written.Count > 10)
            return context.Unhandled(node, $"{called} whose named arguments reorder more than ten values");
        var parts = written.Select(argument => context.Converter.ConvertIr(argument)).ToList();
        string Hole(ExpressionSyntax argument) => "{" + written.IndexOf(argument) + "}";
        var holes = passed.Select(value => Passed(value, Hole(value.Value)));
        var call = Call(holes.Prepend(Hole(template)));
        return isAppended ? $"...{JsExprWriter.Write(JsExpr.Template($"[{call}]", parts))}" : JsExprWriter.Write(JsExpr.Template(call, parts));
    }

    /// <summary>Whether the spelling alone proves an array written in place binds as the params
    /// array itself: an <c>object[]</c> or <c>string[]</c> creation, or a collection expression.</summary>
    private static bool ProvesParamsArray(ExpressionSyntax argument) => Bare(argument) switch
    {
        CollectionExpressionSyntax => true,
        ArrayCreationExpressionSyntax { Type.ElementType: PredefinedTypeSyntax element } =>
            element.Keyword.Text is "object" or "string",
        _ => false,
    };

    /// <summary>The expression parentheses name.</summary>
    private static ExpressionSyntax Bare(ExpressionSyntax expression) =>
        expression is ParenthesizedExpressionSyntax parenthesized ? Bare(parenthesized.Expression) : expression;

    /// <summary>Whether the spelling alone proves <paramref name="argument"/> is text: a string
    /// literal or an interpolated string, which no provider can be.</summary>
    private static bool HoldsText(ExpressionSyntax argument) =>
        argument is LiteralExpressionSyntax { Token.Value: string } or InterpolatedStringExpressionSyntax;

    /// <summary>The type of the value an argument boxes: its own, or, through a cast to
    /// <c>object</c> written by hand, the operand's. <c>(object)0.1f</c> is still a float to the
    /// model, and boxed with its kind it keeps its own digits.</summary>
    private static ITypeSymbol? Boxed(ExpressionSyntax value, ConversionContext context)
    {
        while (true)
        {
            switch (value)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    value = parenthesized.Expression;
                    continue;
                case CastExpressionSyntax cast when context.SemanticHelper.GetType(cast) is { SpecialType: SpecialType.System_Object }:
                    value = cast.Expression;
                    continue;
                default:
                    return context.SemanticHelper.GetType(value);
            }
        }
    }

    /// <summary>The values an array passed as the params array holds when it is written in place:
    /// they are the call's values, as a list of arguments would be, and a resx template's arity is
    /// held against them. Null where only the running program knows, a spread element included.</summary>
    private static IReadOnlyList<(ExpressionSyntax Value, bool Spread)>? ElementsOf(ExpressionSyntax array) => array switch
    {
        // Parentheses and a cast name the same array: `(new object[] { 0.1f })` is still written in place.
        ParenthesizedExpressionSyntax parenthesized => ElementsOf(parenthesized.Expression),
        CastExpressionSyntax cast => ElementsOf(cast.Expression),
        ArrayCreationExpressionSyntax { Initializer: { } initializer } => initializer.Expressions.Select(element => (element, false)).ToList(),
        ImplicitArrayCreationExpressionSyntax { Initializer: var initializer } => initializer.Expressions.Select(element => (element, false)).ToList(),
        CollectionExpressionSyntax collection when collection.Elements.All(element => element is ExpressionElementSyntax or SpreadElementSyntax) =>
            collection.Elements.Select(element => element switch
            {
                SpreadElementSyntax spread => (spread.Expression, true),
                _ => (((ExpressionElementSyntax)element).Expression, false),
            }).ToList(),
        _ => null,
    };

    /// <summary>
    /// Whether the template may write a format specifier (<c>{0:E2}</c>), where an integer has to
    /// say it is one (FormatKind). A constant template is read: a placeholder with a colon writes
    /// one. Any other, a resx accessor included, may, and its integers are boxed.
    /// </summary>
    private static bool MayWriteASpecifier(ExpressionSyntax template, ConversionContext context) =>
        !context.SemanticHelper.TryGetConstantValue(template, out var constant) || constant is not string text
        || WritesASpecifier(text);

    /// <summary>
    /// Whether a composite format string has a placeholder with a specifier, read as
    /// <c>string.Format</c> reads it, left to right: <c>{{</c> is an escaped brace, and anything else
    /// that opens a brace opens a placeholder up to its <c>}</c>. A look-behind for a brace refused
    /// the placeholder in <c>"{{{0:E1}}}"</c>, whose opening brace follows an escaped one (found in
    /// review, #445).
    /// </summary>
    private static bool WritesASpecifier(string template)
    {
        for (var i = 0; i < template.Length; i++)
        {
            if (template[i] != '{') continue;
            if (i + 1 < template.Length && template[i + 1] == '{')
            {
                i++;
                continue;
            }
            var end = template.IndexOf('}', i);
            if (end < 0) return false;
            if (template.IndexOf(':', i, end - i) >= 0) return true;
            i = end;
        }
        return false;
    }

    /// <summary>The element type of a collection, for a spread: an array's, or the T of the
    /// <c>IEnumerable&lt;T&gt;</c> it implements; null where there is none.</summary>
    private static ITypeSymbol? ElementTypeOf(ITypeSymbol? collection) => collection switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol named => named.AllInterfaces.Append(named)
            .FirstOrDefault(type => type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            ?.TypeArguments[0],
        _ => null,
    };

    private static void ValidateResourceTemplate(
        InvocationExpressionSyntax node,
        int argCount,
        IPropertySymbol templateProperty,
        ConversionContext context)
    {
        var designerPath = Services.ResourceClasses.DesignerPathFor(templateProperty.ContainingType);
        var neutralPath = Services.ResxFiles.NeutralPathFor(designerPath);
        if (neutralPath is null) return;
        var values = Services.ResxFiles.Read(neutralPath);
        var key = Services.ResourceClasses.KeyFor(templateProperty);
        if (values is null || !values.TryGetValue(key, out var template)) return;

        var holes = Services.FormatSubset.Read(template, out var error);
        if (holes is null)
        {
            context.Report(node, ConversionSeverity.Error, "EQ2100",
                $"resx template '{key}': {error}.");
            return;
        }

        foreach (var hole in holes)
        {
            if (hole.Index < argCount) continue;
            context.Report(node, ConversionSeverity.Error, "EQ2100",
                $"resx template '{key}' expects argument {{{hole.Index}}} but the call passes only "
                + $"{argCount}. The neutral resx is the arity contract every culture follows.");
            return;
        }

        ValidateCultureTemplates(node, key, designerPath, holes, context);
    }

    /// <summary>
    /// EQ2101: every OTHER culture's template for this key, held against the neutral one. A
    /// translator works in a file the compiler never reads at the call site, so this is the only
    /// place the two can be compared — and an arity drift there is a runtime error in exactly one
    /// language.
    /// </summary>
    private static void ValidateCultureTemplates(
        InvocationExpressionSyntax node,
        string key,
        string designerPath,
        IReadOnlyList<Services.TemplateHole> neutralHoles,
        ConversionContext context)
    {
        var expected = new SortedSet<int>(neutralHoles.Select(hole => hole.Index));

        foreach (var (culture, path) in Services.ResxFiles.VariantsFor(designerPath))
        {
            if (culture.Length == 0) continue; // the neutral one IS the contract
            var values = Services.ResxFiles.Read(path);
            if (values is null || !values.TryGetValue(key, out var template)) continue;

            var holes = Services.FormatSubset.Read(template, out var error);
            if (holes is null)
            {
                context.Report(node, ConversionSeverity.Error, "EQ2101",
                    $"resx template '{key}' in '{culture}': {error}.");
                continue;
            }

            var actual = new SortedSet<int>(holes.Select(hole => hole.Index));
            if (actual.SetEquals(expected)) continue;

            context.Report(node, ConversionSeverity.Error, "EQ2101",
                $"resx template '{key}' in '{culture}' uses "
                + (actual.Count == 0 ? "no placeholders" : "{" + string.Join("}, {", actual) + "}")
                + " but the neutral culture uses "
                + (expected.Count == 0 ? "none" : "{" + string.Join("}, {", expected) + "}")
                + ". A translation that asks for an argument the call never passes throws for the "
                + "readers of that language only.");
        }
    }

    /// <summary>
    /// <c>string.Concat</c> of two values or more: each written into the text as .NET writes it
    /// (<see cref="StringConversion"/>), and the text JOINED. <c>(a + b)</c> added two numbers,
    /// <c>string.Concat(1, 2)</c> answering 3, and wrote a null as "null" and a bool in lower case.
    /// </summary>
    private static string ConcatCall(InvocationExpressionSyntax node, ConversionContext context)
    {
        var arguments = node.ArgumentList.Arguments;
        var parts = arguments
            .Select(argument => StringConversion.ToDotNetString(argument.Expression,
                context.Converter.ConvertIr(argument.Expression), context))
            .ToArray();
        var template = "''" + string.Concat(Enumerable.Range(0, parts.Length).Select(i => " + {" + i + "}"));
        if (context.SemanticHelper.GetSymbol(node) is IMethodSymbol method)
            template = PrimitiveStaticStrategy.BindNamedArguments(template, node, method);
        return JsExprWriter.Write(JsExpr.Template(template, parts));
    }

    /// <summary>
    /// <c>string.Compare</c> by the overload C# bound. With no comparison named it is the current
    /// culture's, case-blind where a bool says so; with a <c>StringComparison</c>, that one; and over
    /// two RANGES where the call gives indexes and a length, each clamped and checked as .NET checks
    /// it. A null orders first. <c>localeCompare</c> over the first two arguments answered all of
    /// them: with a range it compared the first string with an INDEX, and it dropped a case flag and a
    /// comparison. A culture or <c>CompareOptions</c> passed in has no form this side reads, and is
    /// refused rather than dropped.
    /// </summary>
    private static string CompareCall(InvocationExpressionSyntax node, IMethodSymbol method, ConversionContext context)
    {
        var shape = string.Join(",", method.Parameters.Select(parameter => parameter.Type switch
        {
            { SpecialType: SpecialType.System_String } => "s",
            { SpecialType: SpecialType.System_Int32 } => "i",
            { SpecialType: SpecialType.System_Boolean } => "b",
            var type when type.IsNamed("System.StringComparison") => "c",
            _ => "?",
        }));
        var template = shape switch
        {
            "s,s" => $"{Eq.StringCompare}({{0}}, {{1}}, 'currentCulture')",
            "s,s,b" => $"{Eq.StringCompare}({{0}}, {{1}}, {{2}} ? 'currentCultureIgnoreCase' : 'currentCulture')",
            "s,s,c" => $"{Eq.StringCompare}({{0}}, {{1}}, {{2}})",
            "s,i,s,i,i" => $"{Eq.StringCompareRange}({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, false)",
            "s,i,s,i,i,b" => $"{Eq.StringCompareRange}({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, {{5}})",
            "s,i,s,i,i,c" => $"{Eq.StringCompareRangeBy}({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, {{5}})",
            _ => null,
        };
        return template is null
            ? context.Unhandled(node, "string.Compare with a CultureInfo or CompareOptions")
            : Call(template, node, method, context);
    }

    /// <summary>
    /// <c>string.Join(separator, values)</c> by the overload C# bound, each value written as .NET's
    /// <c>ToString</c> writes it (<see cref="StringConversion"/>), a null one as nothing, and a null
    /// separator as none (#441). <c>values.join(separator)</c> called a method only an array has, so a
    /// set, a linked list or a sequence behind an interface threw (#429); it wrote a bool in lower case,
    /// an enum by its key, a float by the double's digits and 1e21 in JavaScript's notation; and the
    /// values a params array takes one by one became <c>1.join(',')</c>, which does not parse.
    /// <list type="bullet">
    /// <item>The values passed one by one (a params array or span in its expanded form) are each
    /// written by their own type, in order, and joined.</item>
    /// <item>A sequence goes to the runtime with the conversion its element type needs, which reads any
    /// sequence by its iterator (an array, a set, a linked list, a dictionary's keys, a generated
    /// sequence, a string by its chars) and refuses a null one by its parameter's name, where an
    /// array's own <c>join</c> met a null with a TypeError.</item>
    /// </list>
    /// </summary>
    internal static string JoinCall(InvocationExpressionSyntax node, IMethodSymbol method, ConversionContext context)
    {
        if (method.Parameters.Length != 2 || context.SemanticHelper.GetOperation(node) is not IInvocationOperation operation)
            return context.Unhandled(node, "string.Join of this overload");
        var separatorArgument = ParameterTemplate.Filling(node, method, 0);
        var valuesParameter = method.Parameters[1];
        var bound = operation.Arguments.FirstOrDefault(argument => SymbolEqualityComparer.Default.Equals(argument.Parameter, valuesParameter));
        if (separatorArgument is null || bound is null) return context.Unhandled(node, "string.Join of this overload");

        context.UsedHelpers.Add(Eq.Import);

        // The values passed one by one: each written by its own type, then joined. The separator is
        // evaluated first and the values in their order, as C# evaluates the call's arguments.
        if (bound.ArgumentKind is ArgumentKind.ParamArray or ArgumentKind.ParamCollection)
        {
            var written = node.ArgumentList.Arguments.Where(argument => argument != separatorArgument).ToList();
            if (written.Any(argument => argument.NameColon is not null))
                return context.Unhandled(node, "string.Join whose values are named one by one");
            var parts = new List<JsExpr> { context.Converter.ConvertIr(separatorArgument.Expression) };
            parts.AddRange(written.Select(argument => StringConversion.ToDotNetString(argument.Expression,
                context.Converter.ConvertIr(argument.Expression), context)));
            var holes = string.Join(", ", Enumerable.Range(1, written.Count).Select(index => "{" + index + "}"));
            if (node.ArgumentList.Arguments.IndexOf(separatorArgument) != 0)
                return context.Unhandled(node, "string.Join whose separator follows its values");
            // Each value is text already, which an array's own join writes as it is, a null as
            // nothing; only a separator that may be null needs the runtime's.
            var template = IsConstantText(separatorArgument.Expression, context)
                ? $"[{holes}].join({{0}})"
                : $"{Eq.StringJoin}({{0}}, [{holes}])";
            return JsExprWriter.Write(JsExpr.Template(template, parts));
        }

        return JoinedSequence("{0}", "{1}", node, method, bound, context);
    }

    /// <summary>
    /// <c>string.Concat</c> of one argument, by the overload C# bound: the text of a value handed as an
    /// <c>object</c>, a null one as nothing, and a sequence's values as <c>string.Join</c> writes them with nothing
    /// between, a null one refused by the parameter's name. The argument was spread into an array for all of them,
    /// which JavaScript refuses for a null and for a number, and which wrote a bool in its own words (#2852).
    /// </summary>
    private static string ConcatOfOne(InvocationExpressionSyntax node, IMethodSymbol method, IArgumentOperation bound, ConversionContext context)
    {
        if (bound.ArgumentKind != ArgumentKind.Explicit || bound.Parameter?.Type is { SpecialType: SpecialType.System_Object })
            return ConcatCall(node, context);
        context.UsedHelpers.Add(Eq.Import);
        return JoinedSequence("''", "{0}", node, method, bound, context);
    }

    /// <summary>The runtime's join over the sequence <paramref name="bound"/> hands, each value written by its own type
    /// and a null sequence refused by its parameter's name, which is <c>values</c> where the call says none.</summary>
    private static string JoinedSequence(string separator, string values, InvocationExpressionSyntax node, IMethodSymbol method,
        IArgumentOperation bound, ConversionContext context)
    {
        var valuesParameter = bound.Parameter!;
        var valuesType = context.SemanticHelper.GetType((ExpressionSyntax)bound.Value.Syntax) ?? valuesParameter.Type;
        // The runtime asks the conversion of a value that is not null, so a nullable element type is
        // its value type, and a string needs none.
        var element = valuesType.GetEnumerableElementType()?.UnwrapNullable()?.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        var probe = element is null ? null : StringConversion.Of(element, JsExpr.Identifier("$value"), context);
        var text = probe is null or JsIdentifier { Name: "$value" } ? null : JsExpr.Arrow("$value", probe);
        var parameter = valuesParameter.Name == "values" ? null : $"'{valuesParameter.Name}'";

        var call = (text, parameter) switch
        {
            (null, null) => $"{Eq.StringJoin}({separator}, {values})",
            (null, _) => $"{Eq.StringJoin}({separator}, {values}, undefined, {parameter})",
            (_, null) => $"{Eq.StringJoin}({separator}, {values}, {JsExprWriter.Write(text)})",
            _ => $"{Eq.StringJoin}({separator}, {values}, {JsExprWriter.Write(text)}, {parameter})",
        };
        return JsExprWriter.Write(ParameterTemplate.Call(call, null, node, method, context));
    }

    /// <summary>Whether a separator is text no run can make null: a constant string or char.</summary>
    private static bool IsConstantText(ExpressionSyntax separator, ConversionContext context) =>
        context.SemanticHelper.TryGetConstantValue(separator, out var constant) && constant is string or char;

    /// <summary>A runtime helper over the call's arguments, each in its PARAMETER's hole and all of
    /// them evaluated in the order they were written.</summary>
    private static string Call(string template, InvocationExpressionSyntax node, IMethodSymbol method, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var parts = node.ArgumentList.Arguments.Select(argument => context.Converter.ConvertIr(argument.Expression)).ToArray();
        return JsExprWriter.Write(JsExpr.Template(PrimitiveStaticStrategy.BindNamedArguments(template, node, method),
            parts));
    }
}
