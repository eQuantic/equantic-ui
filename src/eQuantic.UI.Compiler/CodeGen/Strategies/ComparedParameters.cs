using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The type parameters whose values generic code compares with each other, by <c>IComparable&lt;T&gt;.CompareTo</c> (#3290) or in a
/// sorted collection it makes of them (#3314), and the types that may stand for one.
/// <para>
/// JavaScript is handed no type argument, so the runtime orders two such values by what each shows it is (<c>comparedTo</c>,
/// <c>utils/ordering.ts</c>): a number, a text, a date, an object by its own <c>compareTo</c>. A <c>char</c> and a <c>Guid</c> are
/// texts here, and so is an enum's member, in a tuple: inside the generic code nothing tells them from a <c>string</c>, whose order is
/// the culture's. So the code that closes the parameter over one, which does know it, is refused there, and the generic code builds for
/// every other type.
/// </para>
/// </summary>
internal static class ComparedParameters
{
    /// <summary>Whether <paramref name="method"/> is <c>IComparable&lt;T&gt;</c>'s <c>CompareTo</c>.</summary>
    internal static bool IsCompareTo(IMethodSymbol method) =>
        method is { Name: nameof(IComparable.CompareTo), ContainingType: { MetadataName: "IComparable`1", ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true } } };

    /// <summary>How generic code compares the values of a type parameter: by the contract of the value, as items of a tuple, which .NET
    /// orders each by its type's default comparer, an enum's member and a null among them, or by that comparer as they are.</summary>
    [Flags]
    private enum How { Never = 0, Alone = 1, InATuple = 2, ByDefault = 4 }

    /// <summary>How <paramref name="Code"/>, a member or the whole of a type, compares the values of <paramref name="Parameter"/>.</summary>
    private readonly record struct Question(ITypeParameterSymbol Parameter, ISymbol Code)
    {
        public bool Equals(Question other) => Same(Parameter, other.Parameter) && SymbolEqualityComparer.Default.Equals(Code, other.Code);

        public override int GetHashCode() => HashCode.Combine(Parameter.Ordinal,
            SymbolEqualityComparer.Default.GetHashCode(Parameter.ContainingSymbol), SymbolEqualityComparer.Default.GetHashCode(Code));
    }

    /// <summary>What a code does with the values: how it compares them itself, and what it hands their type on to, alone or in a tuple.</summary>
    private sealed record Use(How Itself, IReadOnlyList<(Question To, bool InATuple)> Handed);

    private static readonly SourceAnswers<Question, Use> Known = new();

    /// <summary>
    /// Refuses what <paramref name="expression"/> closes over a type whose order nothing says inside the generic code that compares it.
    /// A construction hands the type to all the code of the class, which a contract that is not generic may reach, and any other use, a
    /// call, a method group, a property, an indexer, an operator or a conversion, to the one member it names.
    /// </summary>
    internal static void ReportIfUnordered(ExpressionSyntax expression, ConversionContext context)
    {
        // The app's compilation sees every type that may answer a library's interface, and the library's own does not.
        if ((context.ProjectCompilation ?? context.SemanticModel?.Compilation) is not { } compilation) return;
        // A type's name hands nothing on: its constructions are asked, and its members.
        var named = NamesAMember(expression) && !IsAskedAsAWhole(expression) ? context.SemanticHelper.GetSymbol(expression) : null;
        var conversion = (context.SemanticHelper.GetOperation(expression)?.Parent as IConversionOperation) is { IsImplicit: true, OperatorMethod: { } converts }
            ? converts : null;
        foreach (var used in new[] { named, conversion })
        {
            if (used is null or INamedTypeSymbol || Unordered(used, HandedBy(used), compilation) is not { } message) continue;
            context.Report(context.SemanticHelper.Original(expression), ConversionSeverity.Error, "EQ2004", message);
            return;
        }
    }

    /// <summary>The same for a type whose base is closed so, or that takes a default member of an interface closed so.</summary>
    internal static void RefuseAnUnorderedBase(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        var said = new HashSet<SyntaxNode>();
        foreach (var taken in TakenBy(declared, model.Compilation))
        {
            if (Unordered(taken, ClosedBy(taken), converter.ProjectCompilation ?? model.Compilation) is not { } message) continue;
            var holder = taken as INamedTypeSymbol ?? taken.ContainingType;
            // The rest of a partial type's bases are listed in another of its files.
            SyntaxNode at = type.BaseList?.Types.FirstOrDefault(entry => model.GetSymbolInfo(entry.Type).Symbol is INamedTypeSymbol listed
                && listed.AllInterfaces.Prepend(listed).Contains(holder, SymbolEqualityComparer.Default)) ?? (SyntaxNode)type;
            if (said.Add(at)) converter.Report(at, ConversionSeverity.Error, "EQ2004", message);
        }
    }

    /// <summary>What a type takes the code of: its base, whole, and each default member of an interface that nothing of its own answers.
    /// One it writes itself is code of its own, whatever the interface closes.</summary>
    private static IEnumerable<ISymbol> TakenBy(INamedTypeSymbol type, Compilation compilation) =>
        (type.BaseType is { } above ? [above] : Enumerable.Empty<ISymbol>())
            .Concat(DefaultInterfaceMembers.Of(type, compilation).Select(member => member.Implementation));

    /// <summary>
    /// The order handed to the browser with two values of <paramref name="compared"/>, as the JavaScript that names it: a <c>char</c>'s
    /// and a <c>Guid</c>'s, which no value shows, and one for each item of a tuple that holds such an item, a value held as an
    /// <c>object</c> or one that does not compare. Null where the values show it.
    /// </summary>
    internal static string? OrderOf(ITypeSymbol compared) =>
        IsAText(compared) ? "'value'" : compared is INamedTypeSymbol { IsTupleType: true } ? OrderOfAnItem(compared) : null;

    private static string? OrderOfAnItem(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple)
        {
            var items = tuple.TupleElements.Select(item => OrderOfAnItem(item.Type)).ToList();
            return items.All(item => item is null) ? null : $"[{string.Join(", ", items.Select(item => item ?? "undefined"))}]";
        }
        // What stands for a type parameter is asked where it is closed.
        return IsOrdered(value) ? null : ValueOrdering.OfACollection(value);
    }

    /// <summary>Why two values of <paramref name="compared"/> cannot be compared through <c>IComparable&lt;T&gt;</c>, or null where they
    /// can: one of .NET's types the browser has no order for (a <c>Half</c>, a <c>Version</c>), alone or in a tuple. A type of the app's
    /// own is compared with by code of the app's, which is handed it as it is.</summary>
    internal static string? WhyUnordered(ITypeSymbol compared) => WithNoOrder(compared) is not { } part ? null
        : $"Two '{compared.ToDisplayString()}' are compared here, and the browser has no order for a '{part.ToDisplayString()}'. "
            + "Compare what the page reads of each, or compare them in a [ServerAction].";

    private static ITypeSymbol? WithNoOrder(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple) return tuple.TupleElements.Select(item => WithNoOrder(item.Type)).FirstOrDefault(part => part is not null);
        return value is ITypeParameterSymbol || ValueOrdering.OfACollection(value) is not null ? null : value;
    }

    /// <summary>Why <paramref name="closed"/> cannot be closed as <paramref name="handed"/> says, or null where it can.</summary>
    private static string? Unordered(ISymbol closed, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> handed, Compilation compilation)
    {
        if (CodeOf(closed) is not { } code || !IsInSource(code)) return null;
        foreach (var (parameter, argument) in handed)
        {
            var (isOrdered, comparesItself) = (IsOrdered(argument), argument is ITypeParameterSymbol || ComparesItself(argument));
            if (isOrdered && comparesItself) continue;
            var how = Compared(new Question(parameter, code), compilation);
            var (by, name) = (closed.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat), Written(argument));
            if (how.HasFlag(How.Alone) && !comparesItself)
                return $"'{by}' compares two '{name}' by a cast to 'IComparable<{name}>', which a '{name}' is not: .NET throws there, and the browser, "
                    + $"which carries no type arguments at run time, would compare them. Take a 'Comparison<{parameter.Name}>' beside the values and call that.";
            if (isOrdered || how == How.Never || how == How.ByDefault && IsAskedWhatItIs(argument)) continue;
            return $"'{by}' compares two '{name}' through its type parameter "
                + $"'{parameter.Name}', and the browser carries no type arguments at run time: nothing there tells {Held(argument)}. "
                + (how == How.ByDefault
                    ? $"Keep the values in a 'List<{parameter.Name}>' and sort it by a 'Comparison<{parameter.Name}>' taken beside them"
                    : $"Take a 'Comparison<{parameter.Name}>' beside the values and call that") + ", or hand it a type of your own that writes its CompareTo.";
        }

        return null;
    }

    /// <summary>Why a value of the type is not known for what it is.</summary>
    private static string Held(ITypeSymbol argument) => (argument.UnwrapNullable() ?? argument) switch
    {
        { SpecialType: SpecialType.System_Char } => "a char, held as a text, from a string, which orders in the current culture",
        INamedTypeSymbol { IsTupleType: true } => "what each of its items is",
        { TypeKind: TypeKind.Enum } => "an enum's member, held as its name, from a string, whose order is no order of its values",
        var value when value.IsNamed("System.Guid") => "a Guid, held as its text, from a string, which orders in the current culture",
        _ => $"how a '{Written(argument)}' orders",
    };

    /// <summary>The type's name with no mark of what may be null, which changes nothing of how its values order.</summary>
    private static string Written(ITypeSymbol argument) => argument.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString();

    /// <summary>Whether two values of the type order inside generic code as they do in .NET, by what each is.</summary>
    private static bool IsOrdered(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is ITypeParameterSymbol) return true;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple) return tuple.TupleElements.All(item => IsOrdered(item.Type));
        return (value.TypeKind != TypeKind.Enum || value.IsFlagsEnum()) && !IsAText(value)
            && ValueOrdering.OfAKey(value) is "'value'" or "'real'" or "'text'" or "'comparable'";
    }

    /// <summary>Whether .NET's default comparer asks each value of the type what it is, or throws for two of them, which the browser does too.</summary>
    private static bool IsAskedWhatItIs(ITypeSymbol type) => ValueOrdering.OfACollection(type) is "'boxed'" or "'reference'" or "'uncomparable'";

    /// <summary>Whether the browser holds the value as a text that orders by its code units, not in the culture.</summary>
    private static bool IsAText(ITypeSymbol type) => type.SpecialType == SpecialType.System_Char || type.IsNamed("System.Guid");

    private static bool ComparesItself(ITypeSymbol type) =>
        type.AllInterfaces.Any(contract => contract.MetadataName == "IComparable`1" && ValueOrdering.IsAskedOf(contract, type));

    private static bool IsInSource(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);

    /// <summary>The code a use of <paramref name="used"/> hands its type arguments to: a type's whole code where the type is made or
    /// derived from, and otherwise the member.</summary>
    private static ISymbol? CodeOf(ISymbol used) => used switch
    {
        IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType.OriginalDefinition,
        IMethodSymbol { ReducedFrom: { } extension } => extension.OriginalDefinition,
        IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol or INamedTypeSymbol => used.OriginalDefinition,
        _ => null,
    };

    /// <summary>Each type parameter <paramref name="closed"/> closes, its own and those of the types it is declared in, beside what stands for it.</summary>
    private static IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> ClosedBy(ISymbol closed)
    {
        // An extension called on its receiver has the type parameters of the method it is.
        var at = closed is IMethodSymbol { ReducedFrom: not null } reduced ? reduced.GetConstructedReducedFrom() ?? closed : closed;
        if (at is IPropertySymbol or IFieldSymbol or IEventSymbol) at = at.ContainingType;
        for (; at is IMethodSymbol or INamedTypeSymbol; at = at.ContainingSymbol)
        {
            var (parameters, arguments) = at is IMethodSymbol method
                ? (method.OriginalDefinition.TypeParameters, method.TypeArguments)
                : (((INamedTypeSymbol)at).OriginalDefinition.TypeParameters, ((INamedTypeSymbol)at).TypeArguments);
            for (var each = 0; each < parameters.Length; each++) yield return (parameters[each], arguments[each]);
        }
    }

    /// <summary>What of those a use of <paramref name="used"/> hands on. A member of an interface that a type answers hands its own alone:
    /// who closes the interface's writes its code, or is refused where it takes the default (<see cref="RefuseAnUnorderedBase"/>).</summary>
    private static IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> HandedBy(ISymbol used) =>
        IsAnswered(used) && used.ContainingType.TypeKind == TypeKind.Interface
            ? ClosedBy(used).Where(closed => closed.Parameter.ContainingSymbol is IMethodSymbol) : ClosedBy(used);

    /// <summary>Whether another type may answer the member with code of its own.</summary>
    private static bool IsAnswered(ISymbol member) => !member.IsStatic && (member.IsVirtual || member.IsAbstract || member.IsOverride);

    /// <summary>
    /// How the code asked about compares two values of the parameter, itself or in generic code it hands the parameter on to. Each
    /// question is read once, whatever leads to it, so code that calls itself ends, and answers the same whichever way it is reached.
    /// </summary>
    private static How Compared(Question asked, Compilation compilation)
    {
        var how = How.Never;
        var seen = new HashSet<(Question, bool)>();
        var waiting = new Stack<(Question To, bool InATuple)>([(asked, false)]);
        while (waiting.TryPop(out var next))
        {
            if (!seen.Add(next)) continue;
            var use = Known.Of(next.To, compilation, Read);
            how |= next.InATuple && use.Itself != How.Never ? How.InATuple : use.Itself;
            foreach (var (to, inATuple) in use.Handed) waiting.Push((to, next.InATuple || inATuple));
        }

        return how;
    }

    private static Use Read(Question asked, Compilation compilation)
    {
        var how = How.Never;
        var handed = new HashSet<(Question, bool)>();
        foreach (var (code, own) in AnsweredBy(asked, compilation))
        {
            var isAComponents = (code as INamedTypeSymbol ?? code.ContainingType)?.IsUiComponent() == true;
            foreach (var declaration in code.ReadDeclarations().Select(reference => reference.GetSyntax()))
            {
                if (compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
                // A type declared inside this one is asked where it is made.
                var nodes = declaration.DescendantNodes(child => (child == declaration || child is not BaseTypeDeclarationSyntax)
                    && !Parser.ComponentParser.StaysOnTheServer(child, isAComponents, model));
                foreach (var node in nodes)
                {
                    if (KeptInOrder(node, model) is { } kept) how |= HeldIn(kept, own) is How.Alone ? How.ByDefault : HeldIn(kept, own);
                    foreach (var used in UsedBy(node, model)) Ask(used, own);
                }
            }

            if (code is INamedTypeSymbol type)
                foreach (var taken in TakenBy(type, compilation)) Hand(taken, ClosedBy(taken), own);
        }

        return new Use(how, [.. handed]);

        // What compares may be a value held as the interface, which says its type where it was made so outside, and not where this code
        // made it so of its own `T`: nothing here tells the two, so both are asked.
        void Ask(ISymbol used, ITypeParameterSymbol own)
        {
            if (used is IMethodSymbol method && IsCompareTo(method)) how |= HeldIn(method.ContainingType.TypeArguments[0], own);
            else Hand(used, HandedBy(used), own);
        }

        void Hand(ISymbol used, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> closed, ITypeParameterSymbol own)
        {
            if (CodeOf(used) is not { } code || !IsInSource(code)) return;
            foreach (var (theirs, argument) in closed)
                if (HeldIn(argument, own) is not How.Never and var held) handed.Add((new Question(theirs, code), held == How.InATuple));
        }
    }

    /// <summary>What a node uses: the member it names, a type's name naming none, and the conversion C# applies to it.</summary>
    private static IEnumerable<ISymbol> UsedBy(SyntaxNode node, SemanticModel model)
    {
        if (NamesAMember(node) && model.GetSymbolInfo(node).Symbol is { } named and not INamedTypeSymbol) yield return named;
        if (node is ExpressionSyntax expression && model.GetConversion(expression) is { IsUserDefined: true, MethodSymbol: { } conversion }) yield return conversion;
    }

    /// <summary>The type of what a sorted collection made here keeps in order, by its default comparer: any other is refused where the
    /// collection is made (EQ2007). Null for any other node.</summary>
    private static ITypeSymbol? KeptInOrder(SyntaxNode node, SemanticModel model)
    {
        if (node is not (BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax)) return null;
        return model.GetOperation(node)?.Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "SortedSet`1" or "SortedDictionary`2" or "SortedList`2" } made
            && made.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" ? made.TypeArguments[0] : null;
    }

    /// <summary>The code of the source that may answer a question, each with the type parameter that stands there for the one asked about:
    /// the code itself, and for a type parameter of a method another type may answer, each method that does. An interface's default is
    /// one of them where a type takes it. What a class closes for its base or its interface is asked where the class is made.</summary>
    private static IEnumerable<(ISymbol Code, ITypeParameterSymbol Parameter)> AnsweredBy(Question asked, Compilation compilation)
    {
        var (parameter, code) = asked;
        var method = parameter.ContainingSymbol is IMethodSymbol && IsAnswered(code) ? code as IMethodSymbol : null;
        var isAnInterfaces = method?.ContainingType.TypeKind == TypeKind.Interface;
        if (!isAnInterfaces) yield return (code, parameter);
        if (method is null) yield break;
        foreach (var type in compilation.ReferencedCompilations().Prepend(compilation).SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin()))
        {
            if (type.TypeKind == TypeKind.Interface || type.IsKeptOut()) continue;
            var answering = isAnInterfaces
                ? type.AllInterfaces.Where(face => SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, method.ContainingType.OriginalDefinition))
                    .SelectMany(face => face.GetMembers(method.Name)).Where(contract => SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, method))
                    .Select(type.FindImplementationForInterfaceMember)
                : type.GetMembers(method.Name).Where(own => Overrides(own, method));
            foreach (var found in answering.OfType<IMethodSymbol>())
                yield return (found.OriginalDefinition, found.OriginalDefinition.TypeParameters[parameter.Ordinal]);
        }

        static bool Overrides(ISymbol own, IMethodSymbol method)
        {
            for (var at = own as IMethodSymbol; at is not null; at = at.OriginalDefinition.OverriddenMethod)
                if (at.OriginalDefinition.OverriddenMethod is { } above && SymbolEqualityComparer.Default.Equals(above.OriginalDefinition, method)) return true;
            return false;
        }
    }

    /// <summary>One type parameter, whichever model of its file answered it: a local function's are made again by each.</summary>
    private static bool Same(ITypeParameterSymbol one, ITypeParameterSymbol other) =>
        one.Ordinal == other.Ordinal && SymbolEqualityComparer.Default.Equals(one.ContainingSymbol, other.ContainingSymbol);

    /// <summary>Whether <paramref name="type"/> is the parameter, or a tuple that holds one, whose items order each as its own type does.</summary>
    private static How HeldIn(ITypeSymbol type, ITypeParameterSymbol parameter)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is ITypeParameterSymbol own) return Same(own, parameter) ? How.Alone : How.Never;
        return value is INamedTypeSymbol { IsTupleType: true } tuple && tuple.TupleElements.Any(item => HeldIn(item.Type, parameter) != How.Never)
            ? How.InATuple : How.Never;
    }

    private static bool NamesAMember(SyntaxNode node) => node is SimpleNameSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax
        or BaseObjectCreationExpressionSyntax or ElementAccessExpressionSyntax or ElementBindingExpressionSyntax or BinaryExpressionSyntax
        or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or CastExpressionSyntax or AssignmentExpressionSyntax;

    /// <summary>Whether the expression around this one names the same member and is asked for it: a call of a method, or the read a name ends.</summary>
    private static bool IsAskedAsAWhole(ExpressionSyntax expression) => expression.Parent switch
    {
        InvocationExpressionSyntax call => call.Expression == expression,
        MemberAccessExpressionSyntax access => access.Name == expression,
        MemberBindingExpressionSyntax => true,
        _ => false,
    };
}
