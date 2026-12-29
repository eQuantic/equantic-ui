using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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

    /// <summary>
    /// Refuses what <paramref name="expression"/> closes over a type whose order nothing says inside the generic code that compares it.
    /// A construction hands the type to all the code of the class, which a contract that is not generic may reach, and any other use, a
    /// call, a method group, a property, an indexer or an operator, to the one member it names.
    /// </summary>
    internal static void ReportIfUnordered(ExpressionSyntax expression, ConversionContext context)
    {
        if (!NamesAMember(expression) || IsAskedAsAWhole(expression) || context.SemanticModel?.Compilation is not { } compilation) return;
        // A type's name hands nothing on: its constructions are asked, and its members.
        if (context.SemanticHelper.GetSymbol(expression) is { } used and not INamedTypeSymbol && Unordered(used, compilation) is { } message)
            context.Report(context.SemanticHelper.Original(expression), ConversionSeverity.Error, "EQ2004", message);
    }

    /// <summary>The same for a type whose base, or an interface with a default member it takes, is closed so.</summary>
    internal static void RefuseAnUnorderedBase(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree) return;
        foreach (var entry in type.BaseList?.Types.ToArray() ?? [])
        {
            if (model.GetSymbolInfo(entry.Type).Symbol is not INamedTypeSymbol named) continue;
            // An interface has no module of its own to say it in: what one takes closed is said where a type takes that one.
            var closed = named.TypeKind == TypeKind.Interface ? named.AllInterfaces.Prepend(named) : [named];
            if (closed.Select(each => Unordered(each, model.Compilation)).OfType<string>().FirstOrDefault() is { } message)
                converter.Report(entry, ConversionSeverity.Error, "EQ2004", message);
        }
    }

    /// <summary>Why two values of <paramref name="compared"/> cannot be compared through a type parameter held to its
    /// <c>IComparable&lt;T&gt;</c>, or null where they can: the call itself names the type, so a <c>char</c> and a <c>Guid</c> say there
    /// how they order, and a tuple that holds one does not.</summary>
    internal static string? WhyUnordered(ITypeSymbol compared) =>
        IsAText(compared) || IsOrdered(compared) || HasATypeParameter(compared) ? null
            : $"Two '{compared.ToDisplayString()}' are compared here through a type parameter, and the browser carries no type arguments at run time: "
                + $"nothing there tells {Held(compared)}. Take the value as an 'IComparable<{compared.ToDisplayString()}>', which carries its type.";

    /// <summary>Why <paramref name="closed"/> cannot be closed as it is, or null where it can.</summary>
    private static string? Unordered(ISymbol closed, Compilation compilation)
    {
        if (CodeOf(closed) is not { } code || !IsInSource(code)) return null;
        foreach (var (parameter, argument) in ClosedBy(closed))
        {
            if (IsOrdered(argument)) continue;
            var how = Compared(parameter, code, compilation, []);
            // One that is no IComparable of itself is compared by nobody alone: a cast to it throws and a test for it says no, on both sides.
            var isCompared = how.HasFlag(How.InATuple) || how.HasFlag(How.Alone) && ComparesItself(argument);
            if (!isCompared && !(how.HasFlag(How.ByDefault) && !IsAskedWhatItIs(argument))) continue;
            return $"'{closed.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}' compares two '{argument.ToDisplayString()}' through its type parameter "
                + $"'{parameter.Name}', and the browser carries no type arguments at run time: nothing there tells {Held(argument)}. "
                + (isCompared
                    ? $"Take a 'Comparison<{parameter.Name}>' beside the values and call that, or hand it a type of your own that writes its CompareTo."
                    : $"Keep the values in a 'List<{parameter.Name}>' and sort it by a 'Comparison<{parameter.Name}>' taken beside them, or hand it a type of your own that writes its CompareTo.");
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
        _ => $"how a '{argument.ToDisplayString()}' orders",
    };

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
    internal static bool IsAText(ITypeSymbol type) => type.SpecialType == SpecialType.System_Char || type.IsNamed("System.Guid");

    private static bool ComparesItself(ITypeSymbol type) =>
        type.AllInterfaces.Any(contract => contract.MetadataName == "IComparable`1" && ValueOrdering.IsAskedOf(contract, type));

    private static bool HasATypeParameter(ITypeSymbol type) =>
        type is ITypeParameterSymbol || type is INamedTypeSymbol named && named.TypeArguments.Any(HasATypeParameter);

    private static bool IsInSource(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);

    /// <summary>The code a use of <paramref name="used"/> hands its type arguments to: a type's whole code where the type is made or
    /// derived from, and otherwise the member.</summary>
    private static ISymbol? CodeOf(ISymbol used) => used switch
    {
        IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType.OriginalDefinition,
        IMethodSymbol { ReducedFrom: { } extension } => extension.OriginalDefinition,
        IMethodSymbol or IPropertySymbol or IFieldSymbol or INamedTypeSymbol => used.OriginalDefinition,
        _ => null,
    };

    /// <summary>Each type parameter <paramref name="closed"/> closes, its own and those of the types it is declared in, beside what stands for it.</summary>
    private static IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> ClosedBy(ISymbol closed)
    {
        // An extension called on its receiver has the type parameters of the method it is.
        var at = closed is IMethodSymbol { ReducedFrom: not null } reduced ? reduced.GetConstructedReducedFrom() ?? closed : closed;
        if (at is IPropertySymbol or IFieldSymbol) at = at.ContainingType;
        for (; at is IMethodSymbol or INamedTypeSymbol; at = at.ContainingSymbol)
        {
            var (parameters, arguments) = at is IMethodSymbol method
                ? (method.OriginalDefinition.TypeParameters, method.TypeArguments)
                : (((INamedTypeSymbol)at).OriginalDefinition.TypeParameters, ((INamedTypeSymbol)at).TypeArguments);
            for (var each = 0; each < parameters.Length; each++) yield return (parameters[each], arguments[each]);
        }
    }

    /// <summary>
    /// How <paramref name="code"/> compares two values of <paramref name="parameter"/>, itself, in a sorted collection it makes of them or
    /// in generic code it hands the parameter on to. A call of a member that another may answer is what each of those answers with: one nothing writes compares nothing.
    /// </summary>
    /// <remarks><paramref name="asked"/> is every question asked on the way here, one that comes back to where it began being no answer of
    /// its own. Nothing is kept for the next: only a type with no order is asked about, and the files read are noted with each answer.</remarks>
    private static How Compared(ITypeParameterSymbol parameter, ISymbol code, Compilation compilation, List<(ITypeParameterSymbol Parameter, ISymbol Code)> asked)
    {
        if (!IsInSource(code) || asked.Any(one => Same(one.Parameter, parameter) && SymbolEqualityComparer.Default.Equals(one.Code, code))) return How.Never;
        asked.Add((parameter, code));
        var how = How.Never;
        foreach (var (answering, own) in AnsweredBy(code, parameter, compilation).Prepend((code, parameter)))
        {
            var isAComponents = (answering as INamedTypeSymbol ?? answering.ContainingType)?.IsUiComponent() == true;
            foreach (var declaration in answering.ReadDeclarations().Select(reference => reference.GetSyntax()))
            {
                if (compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
                foreach (var node in declaration.DescendantNodes(child => !Parser.ComponentParser.StaysOnTheServer(child, isAComponents, model)))
                    how |= Compared(node, model, own, compilation, asked);
            }
        }

        return how;
    }

    private static How Compared(SyntaxNode node, SemanticModel model, ITypeParameterSymbol parameter, Compilation compilation,
        List<(ITypeParameterSymbol, ISymbol)> asked)
    {
        if (KeptInOrder(node, model) is { } kept) return HeldIn(kept, parameter) is How.Alone ? How.ByDefault : HeldIn(kept, parameter);
        if (!NamesAMember(node) || model.GetSymbolInfo(node).Symbol is not { } used) return How.Never;
        // A type hands its arguments on where it is made, which names its constructor, and in a base list.
        if (used is INamedTypeSymbol && node.Parent is not (BaseTypeSyntax or QualifiedNameSyntax { Parent: BaseTypeSyntax })) return How.Never;
        if (used is IMethodSymbol method && IsCompareTo(method)) return HeldIn(method.ContainingType.TypeArguments[0], parameter);
        if (CodeOf(used) is not { } code || !IsInSource(code)) return How.Never;

        var how = How.Never;
        foreach (var (theirs, argument) in ClosedBy(used))
        {
            var held = HeldIn(argument, parameter);
            if (held == How.Never) continue;
            var inside = Compared(theirs, code, compilation, asked);
            how |= held == How.Alone || inside == How.Never ? inside : How.InATuple;
        }

        return how;
    }

    /// <summary>The type of what a sorted collection made here keeps in order, by its default comparer: any other is refused where the
    /// collection is made (EQ2007). Null for any other node.</summary>
    private static ITypeSymbol? KeptInOrder(SyntaxNode node, SemanticModel model)
    {
        if (node is not (BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax)) return null;
        return model.GetOperation(node)?.Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "SortedSet`1" or "SortedDictionary`2" or "SortedList`2" } made
            && made.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" ? made.TypeArguments[0] : null;
    }

    /// <summary>The members of the source that may answer a call of <paramref name="member"/>, each with the type parameter that stands
    /// there for <paramref name="parameter"/>. What a class closes for its base or its interface is asked where the class is made.</summary>
    private static IEnumerable<(ISymbol Code, ITypeParameterSymbol Parameter)> AnsweredBy(ISymbol member, ITypeParameterSymbol parameter, Compilation compilation)
    {
        if (parameter.ContainingSymbol is not IMethodSymbol || member is not IMethodSymbol { IsStatic: false } method) yield break;
        var isAnInterfaces = method.ContainingType.TypeKind == TypeKind.Interface;
        if (!isAnInterfaces && !(method.IsVirtual || method.IsAbstract || method.IsOverride)) yield break;
        foreach (var type in compilation.ReferencedCompilations().Prepend(compilation).SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin()))
        {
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
        or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or CastExpressionSyntax;

    /// <summary>Whether the expression around this one names the same member and is asked for it: a call of a method, or the read a name ends.</summary>
    private static bool IsAskedAsAWhole(ExpressionSyntax expression) => expression.Parent switch
    {
        InvocationExpressionSyntax call => call.Expression == expression,
        MemberAccessExpressionSyntax access => access.Name == expression,
        MemberBindingExpressionSyntax => true,
        _ => false,
    };
}
