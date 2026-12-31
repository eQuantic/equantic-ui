using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What generic code does with the values of its type parameters that takes their type to do as .NET does it: compare two
/// (<see cref="ComparedParameters"/>) and write one as text (<see cref="WrittenParameters"/>). JavaScript is handed no type argument,
/// so the code that closes the parameter, which does know the type, is asked there, over all the code it hands the type to, and refused
/// where nothing inside could tell. The generic code builds for every other type.
/// </summary>
internal static class GenericCode
{
    /// <summary>What <paramref name="Code"/>, a member or the whole of a type, does with the values of <paramref name="Parameter"/> where it is
    /// handed <paramref name="Functions"/> (<see cref="HandedFunctions"/>).</summary>
    private readonly record struct Question(ITypeParameterSymbol Parameter, ISymbol Code, string Functions)
    {
        public bool Equals(Question other) => Same(Parameter, other.Parameter) && SymbolEqualityComparer.Default.Equals(Code, other.Code) && Functions == other.Functions;

        public override int GetHashCode() => HashCode.Combine(Parameter.Ordinal,
            SymbolEqualityComparer.Default.GetHashCode(Parameter.ContainingSymbol), SymbolEqualityComparer.Default.GetHashCode(Code), Functions);
    }

    /// <summary>How a code hands the type on: as it is, as an item of a tuple, with a value nothing told the text of, and from a member
    /// that runs only where code names it, whose texts are asked there and not where its type is made. One inside a record or a pair is
    /// written with it, and is no value the code compares.</summary>
    [Flags]
    private enum Through { AsItIs = 0, InATuple = 1, Untold = 2, OnlyCompared = 4, OnlyWritten = 8 }

    /// <summary>What a code does with the values: by itself, and what it hands their type on to.</summary>
    private sealed record Use(Does Itself, IReadOnlyList<(Question To, Through Through)> Handed);

    private static readonly SourceAnswers<Question, Use> Known = new();

    /// <summary>
    /// Refuses what <paramref name="expression"/> closes over a type the generic code cannot do with what it does. A construction hands
    /// the type to all the code of the class, which a contract that is not generic may reach, and any other use, a call, a method group,
    /// a property, an indexer, an operator or a conversion, to the one member it names. What the expression writes as text is asked too.
    /// </summary>
    internal static void ReportIfRefused(ExpressionSyntax expression, ConversionContext context)
    {
        // The app's compilation sees every type that may answer a library's interface, and the library's own does not.
        if ((context.ProjectCompilation ?? context.SemanticModel?.Compilation) is not { } compilation) return;
        // A type's name hands nothing on: its constructions are asked, and its members.
        var named = NamesAMember(expression) && !IsAskedAsAWhole(expression, context.SemanticHelper.GetSymbol) ? context.SemanticHelper.GetSymbol(expression) : null;
        var operation = context.SemanticHelper.GetOperation(expression);
        var conversion = (operation?.Parent as IConversionOperation) is { IsImplicit: true, OperatorMethod: { } converts } ? converts : null;
        var refused = new[] { named, conversion }.Where(used => used is not (null or INamedTypeSymbol))
            .Select(used => Refused(used!, HandedBy(used!), ReferenceEquals(used, named) ? HandedOver.At(operation) : HandedOver.Nothing, compilation))
            .Concat(NamedInside(operation).Select(member => Refused(member, HandedBy(member), HandedOver.Nothing, compilation))).FirstOrDefault(message => message is not null)
            ?? WrittenParameters.Unwritten(operation, compilation);
        if (refused is not null) context.Report(context.SemanticHelper.Original(expression), ConversionSeverity.Error, "EQ2004", refused);
    }

    /// <summary>The members an expression names where no expression of its own does: what an initializer gives, and what a pattern reads.</summary>
    private static IEnumerable<ISymbol> NamedInside(IOperation? operation) => operation switch
    {
        IObjectCreationOperation { Initializer: { } given } => GivenIn(given),
        IWithOperation { Initializer: { } given } => GivenIn(given),
        IIsPatternOperation { Pattern: var pattern } => ReadIn(pattern),
        ISwitchExpressionOperation { Arms: var arms } => arms.SelectMany(arm => ReadIn(arm.Pattern)),
        _ => [],
    };

    private static IEnumerable<ISymbol> GivenIn(IObjectOrCollectionInitializerOperation given) => given.Initializers.SelectMany(one => one switch
    {
        ISimpleAssignmentOperation { Target: IPropertyReferenceOperation { Property: var property } } => [property],
        IMemberInitializerOperation { Initializer: var inside } => GivenIn(inside),
        _ => Enumerable.Empty<ISymbol>(),
    });

    private static IEnumerable<ISymbol> ReadIn(IPatternOperation pattern) => pattern.DescendantsAndSelf().OfType<IPropertySubpatternOperation>()
        .Select(part => part.Member).OfType<IPropertyReferenceOperation>().Select(read => read.Property);

    /// <summary>Why <paramref name="closed"/> cannot be closed as <paramref name="handed"/> says, or null where it can.</summary>
    internal static string? Refused(ISymbol closed, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> handed, HandedOver use, Compilation compilation) =>
        CodeOf(closed) is not { } code || !IsInSource(code) ? null
        : ComparedParameters.Unordered(closed, handed, code, use.Functions, compilation) ?? WrittenParameters.Unwritten(closed, handed, code, use, compilation);

    /// <summary>The same for a type whose base is closed so, or that takes a default member of an interface closed so.</summary>
    internal static void RefuseABase(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        var said = new HashSet<SyntaxNode>();
        var compilation = converter.ProjectCompilation ?? model.Compilation;
        foreach (var taken in TakenBy(declared, model.Compilation))
        {
            var use = taken is INamedTypeSymbol ? new HandedOver(false, HandedFunctions.ToTheBase(declared, "", compilation)) : HandedOver.Nothing;
            if (Refused(taken, ClosedBy(taken), use, compilation) is not { } message) continue;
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
    internal static IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> ClosedBy(ISymbol closed)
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
    /// who closes the interface's writes its code, or is refused where it takes the default (<see cref="RefuseABase"/>).</summary>
    private static IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> HandedBy(ISymbol used) =>
        IsAnswered(used) && used.ContainingType.TypeKind == TypeKind.Interface
            ? ClosedBy(used).Where(closed => closed.Parameter.ContainingSymbol is IMethodSymbol) : ClosedBy(used);

    /// <summary>Whether another type may answer the member with code of its own.</summary>
    private static bool IsAnswered(ISymbol member) => !member.IsStatic && (member.IsVirtual || member.IsAbstract || member.IsOverride);

    /// <summary>
    /// What <paramref name="code"/> does with the values of <paramref name="parameter"/>, itself or in generic code it hands the
    /// parameter on to. Each question is read once, whatever leads to it, so code that calls itself ends, and answers the same whichever
    /// way it is reached.
    /// </summary>
    /// <param name="parameter">The type parameter.</param>
    /// <param name="code">The code.</param>
    /// <param name="functions">The functions it is handed (<see cref="HandedFunctions.At"/>).</param>
    /// <param name="compilation">The app's compilation.</param>
    internal static Does With(ITypeParameterSymbol parameter, ISymbol code, string functions, Compilation compilation)
    {
        var does = Does.Nothing;
        var seen = new HashSet<(Question, Through)>();
        var waiting = new Stack<(Question To, Through Through)>([(new Question(parameter, code, functions), Through.AsItIs)]);
        while (waiting.TryPop(out var next))
        {
            if (!seen.Add(next)) continue;
            var use = Known.Of(next.To, compilation, Read);
            does |= Seen(use.Itself, next.Through);
            foreach (var (to, through) in use.Handed) waiting.Push((to, next.Through | through));
        }

        return does;
    }

    /// <summary>What a code does by itself, for the value that reached it so.</summary>
    private static Does Seen(Does itself, Through through)
    {
        if (through.HasFlag(Through.InATuple) && (itself & Does.Compares) != Does.Nothing) itself = itself & ~Does.Compares | Does.ComparesInATuple;
        if (through.HasFlag(Through.OnlyCompared)) itself &= Does.Compares;
        if (through.HasFlag(Through.OnlyWritten)) itself &= Does.Writes;
        if (!through.HasFlag(Through.Untold)) return itself;
        if (itself.HasFlag(Does.WritesOneTold)) itself |= Does.WritesOneUntold;
        if (itself.HasFlag(Does.WritesFormattedTold)) itself |= Does.WritesFormattedUntold;
        return itself & ~Does.WritesTold;
    }

    private static Use Read(Question asked, Compilation compilation)
    {
        var does = Does.Nothing;
        var handed = new HashSet<(Question, Through)>();
        var models = new Dictionary<SyntaxTree, SemanticModel?>();
        foreach (var (code, own) in AnsweredBy(asked, compilation))
        {
            var isAComponents = (code as INamedTypeSymbol ?? code.ContainingType)?.IsUiComponent() == true;
            foreach (var declaration in code.ReadDeclarations().Select(reference => reference.GetSyntax()))
            {
                if (ModelOf(declaration.SyntaxTree) is not { } model) continue;
                // A type declared inside this one is asked where it is made.
                var nodes = declaration.DescendantNodes(child => (child == declaration || child is not BaseTypeDeclarationSyntax)
                    && !Parser.ComponentParser.StaysOnTheServer(child, isAComponents, model));
                foreach (var node in nodes)
                {
                    if (ComparedParameters.KeptInOrder(node, model) is { } kept)
                        does |= HeldIn(kept, own) is Does.ComparesAlone ? Does.ComparesByDefault : HeldIn(kept, own);
                    foreach (var used in UsedBy(node, model)) Ask(used, node, model);
                    foreach (var text in WrittenParameters.TextsAt(node, model, compilation))
                    {
                        if (From(node, text.Value, text.IsTold, model) is not { } through) continue;
                        if (text.Of is IMethodSymbol writes) Hand(writes, ClosedBy(writes), own, through, "");
                        else if (text.Of is ITypeParameterSymbol written && Same(written, own))
                            does |= Seen(text.IsFormatted ? Does.WritesFormattedTold : Does.WritesOneTold, through);
                    }
                }
            }

            if (code is INamedTypeSymbol type)
                foreach (var taken in TakenBy(type, compilation))
                    Hand(taken, ClosedBy(taken), own, Through.AsItIs, taken is INamedTypeSymbol ? HandedFunctions.ToTheBase(type, asked.Functions, compilation) : "");

            // What compares may be a value held as the interface, which says its type where it was made so outside, and not where this
            // code made it so of its own `T`: nothing here tells the two, so both are asked.
            void Ask(ISymbol used, SyntaxNode node, SemanticModel model)
            {
                if (used is IMethodSymbol method && ComparedParameters.IsCompareTo(method))
                {
                    if (model.GetOperation(node) is var compares && From(node, compares, isTold: true, model) is not null) does |= HeldIn(method.ContainingType.TypeArguments[0], own);
                }
                else if (CodeOf(used) is { } reached && IsInSource(reached) && HandedBy(used).Any(closed => IsHeldIn(closed.Argument, own, compilation))
                    && model.GetOperation(node) is var use && From(node, use, ToldValues.AreHanded(use, used, compilation), model, HandedFunctions.HandsOnTheObjects(use)) is { } through)
                    Hand(used, HandedBy(used), own, through, HandedFunctions.At(use, asked.Functions, code, compilation));
            }

            // Null where it does not run for the functions this code was handed. What stands for one the object holds is asked where the object
            // is made, whichever member it is in, and so is what takes that one on.
            Through? From(SyntaxNode node, IOperation? at, bool isTold, SemanticModel model, bool takesTheObjects = false)
            {
                var told = isTold ? Through.AsItIs : Through.Untold;
                return (at is null ? HandedFunctions.Runs.WhereItIs : HandedFunctions.Where(at, code, asked.Functions, compilation)) switch
                {
                    HandedFunctions.Runs.WhereItIs => code is INamedTypeSymbol && !takesTheObjects && WrittenParameters.RunsWhereNamed(node, model) ? told | Through.OnlyCompared : told,
                    HandedFunctions.Runs.WhereItsObjectIsMade => told,
                    _ => null,
                };
            }
        }

        return new Use(does, [.. handed]);

        SemanticModel? ModelOf(SyntaxTree tree) => models.TryGetValue(tree, out var known) ? known : models[tree] = compilation.ModelOf(tree);

        void Hand(ISymbol used, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> closed, ITypeParameterSymbol own, Through through, string functions)
        {
            if (CodeOf(used) is not { } code || !IsInSource(code)) return;
            foreach (var (theirs, argument) in closed)
                if (IsHeldIn(argument, own, compilation))
                    handed.Add((new Question(theirs, code, functions), through | HeldIn(argument, own) switch
                    {
                        Does.ComparesInATuple => Through.InATuple,
                        Does.Nothing => Through.OnlyWritten,
                        _ => Through.AsItIs,
                    }));
        }
    }

    /// <summary>What a node uses: the member it names, a type's name naming none, and the conversion C# applies to it.</summary>
    private static IEnumerable<ISymbol> UsedBy(SyntaxNode node, SemanticModel model)
    {
        if (NamesAMember(node) && !IsAskedAsAWhole((ExpressionSyntax)node, each => model.GetSymbolInfo(each).Symbol) && model.GetSymbolInfo(node).Symbol is { } named and not INamedTypeSymbol) yield return named;
        if (node is ExpressionSyntax expression && model.GetConversion(expression) is { IsUserDefined: true, MethodSymbol: { } conversion }) yield return conversion;
    }

    /// <summary>The code of the source that may answer a question, each with the type parameter that stands there for the one asked about:
    /// the code itself, and for a type parameter of a method another type may answer, each method that does. An interface's default is
    /// one of them where a type takes it. What a class closes for its base or its interface is asked where the class is made.</summary>
    private static IEnumerable<(ISymbol Code, ITypeParameterSymbol Parameter)> AnsweredBy(Question asked, Compilation compilation)
    {
        var (parameter, code, _) = asked;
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

    /// <summary>Whether a value of <paramref name="type"/> holds one of the parameter's that is compared or written with it.</summary>
    private static bool IsHeldIn(ITypeSymbol type, ITypeParameterSymbol parameter, Compilation compilation) =>
        HeldIn(type, parameter) != Does.Nothing || type.MentionsTypeParameter()
            && WrittenParameters.PartsOf(type, compilation).Any(part => part.Of is ITypeParameterSymbol written && Same(written, parameter));

    /// <summary>One type parameter, whichever model of its file answered it: a local function's are made again by each.</summary>
    private static bool Same(ITypeParameterSymbol one, ITypeParameterSymbol other) =>
        one.Ordinal == other.Ordinal && SymbolEqualityComparer.Default.Equals(one.ContainingSymbol, other.ContainingSymbol);

    /// <summary>Whether <paramref name="type"/> is the parameter, or a tuple that holds one, whose items order each as its own type does.</summary>
    private static Does HeldIn(ITypeSymbol type, ITypeParameterSymbol parameter)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is ITypeParameterSymbol own) return Same(own, parameter) ? Does.ComparesAlone : Does.Nothing;
        return value is INamedTypeSymbol { IsTupleType: true } tuple && tuple.TupleElements.Any(item => HeldIn(item.Type, parameter) != Does.Nothing)
            ? Does.ComparesInATuple : Does.Nothing;
    }

    private static bool NamesAMember(SyntaxNode node) => node is SimpleNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or InvocationExpressionSyntax
        or BaseObjectCreationExpressionSyntax or ElementAccessExpressionSyntax or ElementBindingExpressionSyntax or BinaryExpressionSyntax
        or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or CastExpressionSyntax or AssignmentExpressionSyntax;

    /// <summary>Whether the expression around this one names the same member and is asked for it: a call of a method, or the read a name
    /// ends. A call of the function a member holds, or another call answers, names that function.</summary>
    private static bool IsAskedAsAWhole(ExpressionSyntax expression, Func<ExpressionSyntax, ISymbol?> named) => expression.Parent switch
    {
        InvocationExpressionSyntax call => call.Expression == expression && expression is SimpleNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
            && named(expression) is IMethodSymbol,
        MemberAccessExpressionSyntax access => access.Name == expression,
        MemberBindingExpressionSyntax => true,
        _ => false,
    };

    /// <summary>The type's name with no mark of what may be null, which a message about its values has no use for.</summary>
    internal static string Named(ITypeSymbol argument) => argument.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString();
}
