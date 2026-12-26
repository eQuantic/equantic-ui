using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members of a component that some of its methods write, through the methods of the component they
/// call, a derived type's override of one included.
/// <para>
/// A member is written by an assignment, by <c>++</c>, through <c>out</c> or <c>ref</c>, by the setter of
/// another property, and by a call made on it for its effect alone (<c>_rows.AddRange(loaded);</c>). Code
/// that hands the component itself to something else (<c>loader.Fill(this)</c>) may write any member.
/// </para>
/// <para>
/// What it does to an object a member holds is told apart from what it writes (<see cref="Work"/>): a local that names
/// the object is followed, and so are a property or a method of the component that answers with it, the parameter of a
/// function handed to a call on it (<c>_carts.ForEach(cart => cart.See())</c>) and a query's range variable. A list .NET
/// makes of what another holds (<c>_carts.ToList()</c>) has the same objects in it and is itself no member's. A call the
/// object is handed to, or whose answer is read, is listed with its method, which a caller may read to learn whether it
/// only asked (<see cref="HeldChanges.MayChange"/>).
/// </para>
/// </summary>
internal sealed class MemberWrites
{
    private readonly ComponentChain _chain;
    private readonly Compilation _compilation;
    private readonly HashSet<ISymbol> _written = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _read = new(SymbolEqualityComparer.Default);
    /// <summary>The members whose objects each local, a function's parameter and a query's range variable among them, names.</summary>
    private readonly Dictionary<ISymbol, HashSet<ISymbol>> _named = new(SymbolEqualityComparer.Default);
    /// <summary>The locals that hold a collection .NET made of what a member holds.</summary>
    private readonly HashSet<ISymbol> _copies = new(SymbolEqualityComparer.Default);
    /// <summary>The members being followed to what they answer with, so one that answers with itself ends.</summary>
    private readonly HashSet<ISymbol> _following = new(SymbolEqualityComparer.Default);
    private readonly List<HeldWork> _work = [];

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public MemberWrites(ComponentChain chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
    }

    /// <summary>Whether something that was read hands the work to code that is not.</summary>
    public bool MayWriteAny { get; set; }

    /// <summary>Whether the code that was read writes <paramref name="member"/>.</summary>
    public bool Writes(ISymbol member) => _written.Contains(member.OriginalDefinition);

    /// <summary>Whether <paramref name="member"/> is written, or may be by code that was not read.</summary>
    public bool MayWrite(ISymbol member) => MayWriteAny || Writes(member);

    /// <summary>What the code that was read does to the objects the component's members hold, in the order it was read.</summary>
    public IReadOnlyList<HeldWork> Work => _work;

    /// <summary>Reads what <paramref name="method"/> does to the object it is handed as <paramref name="parameter"/>, which
    /// <see cref="Work"/> then lists as a member's.</summary>
    public void ReadFor(IMethodSymbol method, IParameterSymbol parameter)
    {
        _named[parameter.OriginalDefinition] = new(SymbolEqualityComparer.Default) { parameter.OriginalDefinition };
        Read(method);
    }

    /// <summary>Reads <paramref name="method"/>, and each method of the component it calls.</summary>
    public void Read(IMethodSymbol method)
    {
        if (!_read.Add(method.OriginalDefinition)) return;
        // `this` in another class's code is that class's object, and never the component.
        var isOwn = _chain.IndexOf(method.ContainingType) >= 0;
        // A base's prefetch that calls `LoadAsync()` runs the one the component overrides it with.
        foreach (var other in _chain.OverridesOf(method).OfType<IMethodSymbol>()) Read(other);

        foreach (var reference in method.OriginalDefinition.ReadDeclarations())
        {
            var declaration = reference.GetSyntax();
            if (_compilation.ModelOf(declaration.SyntaxTree) is not { } model)
            {
                MayWriteAny = true;
                continue;
            }

            foreach (var node in declaration.DescendantNodes())
            {
                Name(node, model);
                WorkedOn(node, method, model);
                Read(node, isOwn, model);
            }
        }
    }

    private void Read(SyntaxNode node, bool isOwn, SemanticModel model)
    {
        if (ComponentChain.TargetOf(node) is { } target) Write(target, model);
        switch (node)
        {
            // A method named and not called is handed on to be: `Task.Run(Load)`.
            case SimpleNameSyntax name when IsHandedOn(name) && model.GetSymbolInfo(name).Symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } named
                && _chain.IndexOf(named.ContainingType) >= 0:
                Read(named);
                break;
            // `this.Name` reads or writes one member, and `this` anywhere else is the component handed on.
            case ThisExpressionSyntax { Parent: not MemberAccessExpressionSyntax } when isOwn:
                MayWriteAny = true;
                break;
            case InvocationExpressionSyntax call:
                Read(call, isOwn, model);
                break;
        }
    }

    private void Read(InvocationExpressionSyntax call, bool isOwn, SemanticModel model)
    {
        if (model.GetOperation(call) is IInvocationOperation { TargetMethod: var target } made)
        {
            // The component's own, a static helper and a local function included, which have no instance.
            if (made.Instance is null or IInstanceReferenceOperation && _chain.IndexOf(target.ContainingType) >= 0)
            {
                Read(target);
                return;
            }

            // An extension of the component takes it whole: `this.Fill(rows)`.
            var isHandedOn = isOwn && call.Expression is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } && !IsInherited(target);
            if (isHandedOn) MayWriteAny = true;
            // Code the build has the source of says what it does to the component it is handed.
            if (isHandedOn || isOwn && call.ArgumentList.Arguments.Any(argument => argument.Expression is ThisExpressionSyntax))
                Read(target.ReducedFrom ?? target);
        }

        // The whole statement, through an `await` and a `?.`: a call whose answer something reads was made for the answer.
        if (IsForItsEffect(call)) _written.UnionWith(Reached(Whole(call), model).Where(ComponentChain.CanBeFilled));
    }

    /// <summary>Whether a name stands for the method it names, and not for a call of it.</summary>
    private static bool IsHandedOn(SimpleNameSyntax name) => name.WithReceiver() is var whole
        && !(whole.Parent is InvocationExpressionSyntax call && call.Expression == whole) && whole.Parent is not (ConditionalAccessExpressionSyntax or InvocationExpressionSyntax);

    /// <summary>What a pattern's name is the value of, or a part of: the value an <c>is</c> or a <c>switch</c> asks, and the
    /// collection a <c>foreach</c> takes apart.</summary>
    private static ExpressionSyntax? Asked(SyntaxNode designation) =>
        designation.Ancestors().Select(outer => outer switch
        {
            IsPatternExpressionSyntax test => test.Expression,
            SwitchStatementSyntax choice => choice.Expression,
            SwitchExpressionSyntax choice => choice.GoverningExpression,
            ForEachVariableStatementSyntax loop => loop.Expression,
            _ => null,
        }).FirstOrDefault(asked => asked is not null);

    /// <summary>Follows what names an object a member holds: <c>var form = _form</c>, the item of a loop or of a query over
    /// <c>_baskets</c>, <c>_form.Field("email") is { } email</c>, <c>case Cart cart</c>, a function's parameter.</summary>
    private void Name(SyntaxNode node, SemanticModel model)
    {
        if (node is AnonymousFunctionExpressionSyntax function)
        {
            NameParametersOf(function, model);
            return;
        }

        var (local, named) = node switch
        {
            VariableDeclaratorSyntax { Initializer.Value: { } value } => (model.GetDeclaredSymbol(node), value),
            ForEachStatementSyntax loop => (model.GetDeclaredSymbol(loop), loop.Expression),
            SingleVariableDesignationSyntax => (model.GetDeclaredSymbol(node), Asked(node)),
            AssignmentExpressionSyntax { Left: IdentifierNameSyntax name } given when model.GetSymbolInfo(name).Symbol is ILocalSymbol assigned =>
                (assigned, given.Right),
            FromClauseSyntax from => (model.GetDeclaredSymbol(from), from.Expression),
            LetClauseSyntax let => (model.GetDeclaredSymbol(let), let.Expression),
            JoinClauseSyntax join => (model.GetDeclaredSymbol(join), join.InExpression),
            JoinIntoClauseSyntax { Parent: JoinClauseSyntax join } into => (model.GetDeclaredSymbol(into), join.InExpression),
            QueryContinuationSyntax rest => (model.GetDeclaredSymbol(rest), rest.FirstAncestorOrSelf<QueryExpressionSyntax>()?.FromClause.Expression),
            _ => default((ISymbol?, ExpressionSyntax?)),
        };
        if (local is null || named is null) return;
        if (local is ILocalSymbol { Type: var type })
        {
            if (!MayHoldAnObject(type)) return;
            // A method of the app's answers with a list of its own making as often as with the one its object holds.
            if (IsOfThePlatform(type) && AsksTheApp(named, model)) return;
        }

        if (HeldBy(named, model) is not { Count: > 0 } members) return;
        Name(local, members);
        if (IsACopy(named, model)) _copies.Add(local);
    }

    private void Name(ISymbol local, HashSet<ISymbol> members)
    {
        if (_named.TryGetValue(local, out var known)) known.UnionWith(members);
        else _named[local] = new(members, SymbolEqualityComparer.Default);
    }

    /// <summary>A function handed to a call is called with what the call works on: <c>cart</c> of <c>_carts.Sum(cart => …)</c>.</summary>
    private void NameParametersOf(AnonymousFunctionExpressionSyntax function, SemanticModel model)
    {
        if (model.GetSymbolInfo(function).Symbol is not IMethodSymbol { Parameters: { Length: > 0 } parameters }) return;
        var held = new HashSet<ISymbol>(HandedBeside(function, model).SelectMany(source => HeldBy(source, model)), SymbolEqualityComparer.Default);
        if (held.Count == 0) return;
        foreach (var parameter in parameters.Where(parameter => MayHoldAnObject(parameter.Type))) Name(parameter, held);
    }

    /// <summary>What the call a function is handed to may call it with: what it is made on, and what else .NET's own is handed
    /// (<c>Array.ForEach(_carts, cart => …)</c>). One of the app's is read, and says itself what it does with the rest.</summary>
    private static IEnumerable<ExpressionSyntax> HandedBeside(ExpressionSyntax function, SemanticModel model)
    {
        if (function.Parent is not ArgumentSyntax { Parent.Parent: ExpressionSyntax call } || model.GetSymbolInfo(call).Symbol is not IMethodSymbol taking) return [];
        IEnumerable<ExpressionSyntax> on = call is InvocationExpressionSyntax made && ReceiverOf(made) is { } receiver ? [receiver] : [];
        return BoundaryShape.IsPlatform(taking.ContainingType)
            ? on.Concat(ArgumentsOf(call).Select(argument => argument.Expression).Where(other => other != function && other is not AnonymousFunctionExpressionSyntax))
            : on;
    }

    /// <summary>Whether what <paramref name="value"/> names is the answer of a method of the app's, the component's own apart,
    /// which are read (<see cref="AnsweredBy"/>).</summary>
    private bool AsksTheApp(ExpressionSyntax value, SemanticModel model) =>
        value.DescendantNodesAndSelf(inner => inner is not BaseArgumentListSyntax).OfType<InvocationExpressionSyntax>()
            .Any(call => model.GetSymbolInfo(call).Symbol is not IMethodSymbol asked
                || !BoundaryShape.IsPlatform(asked.ContainingType) && _chain.IndexOf(asked.ContainingType) < 0);

    /// <summary>
    /// Whether <paramref name="value"/> is a collection of its own that holds what another does: <c>_carts.Where(…).ToList()</c>,
    /// <c>[.. _carts]</c>, <c>new List&lt;Cart&gt;(_carts)</c>, a query. What is put in it, or taken out, is no member's. A
    /// method that answers with an item, <c>First()</c>, answers with the very object the member's collection holds.
    /// </summary>
    private bool IsACopy(ExpressionSyntax value, SemanticModel model)
    {
        switch (value)
        {
            case ParenthesizedExpressionSyntax inner:
                return IsACopy(inner.Expression, model);
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure:
                return IsACopy(sure.Operand, model);
            case AwaitExpressionSyntax awaited:
                return IsACopy(awaited.Expression, model);
            case ConditionalAccessExpressionSyntax asked:
                return IsACopy(asked.WhenNotNull, model);
            case QueryExpressionSyntax or CollectionExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax:
                return true;
            // .NET's `Collection<T>` works on the list it is made over.
            case BaseObjectCreationExpressionSyntax:
                return model.GetTypeInfo(value).Type is INamedTypeSymbol { MetadataName: not "Collection`1" } made && BoundaryShape.IsPlatform(made);
            case IdentifierNameSyntax when model.GetSymbolInfo(value).Symbol is ILocalSymbol local:
                return _copies.Contains(local);
            case InvocationExpressionSyntax when model.GetSymbolInfo(value).Symbol is IMethodSymbol called:
                if (_chain.IndexOf(called.ContainingType) < 0)
                    return BoundaryShape.IsPlatform(called.ContainingType) && called.OriginalDefinition.ReturnType.TypeKind != TypeKind.TypeParameter;
                if (!_following.Add(called.OriginalDefinition)) return false;
                var answers = AnswersOf(called).ToList();
                var areCopies = answers.Count > 0 && answers.All(answer => IsACopy(answer.Value, answer.Model));
                _following.Remove(called.OriginalDefinition);
                return areCopies;
            default:
                return false;
        }
    }

    /// <summary>Notes what <paramref name="node"/> does to an object a member holds.</summary>
    private void WorkedOn(SyntaxNode node, IMethodSymbol method, SemanticModel model)
    {
        // A local given another object, or a parameter that is the method's own, is no change to the one it named.
        foreach (var target in ComponentChain.TargetOf(node) is { } written ? PartsOf(written) : [])
            if (!(target is IdentifierNameSyntax && model.GetSymbolInfo(target).Symbol is ILocalSymbol
                    or IParameterSymbol { RefKind: RefKind.None, ContainingSymbol: not IMethodSymbol { MethodKind: MethodKind.Constructor } }))
                Note(target, Named(target, model), isWritten: true);
        // One handed on to be called may be called: `rows.ForEach(_cart.Add)`.
        if (node is MemberAccessExpressionSyntax group && IsHandedOn(group.Name) && model.GetSymbolInfo(group.Name).Symbol is IMethodSymbol handed)
            Note(group.Expression, handed.ReducedFrom ?? handed, handed);
        // …and then with what the call it goes to works on: `_carts.ForEach(Touch)`.
        if (node is SimpleNameSyntax name && IsHandedOn(name) && model.GetSymbolInfo(name).Symbol is IMethodSymbol { ContainingType: { } declaring } touching
            && !BoundaryShape.IsPlatform(declaring) && (touching.ReducedFrom ?? touching).OriginalDefinition is var definition)
            foreach (var source in HandedBeside(name.WithReceiver(), model))
                foreach (var parameter in definition.Parameters.Where(parameter => MayHoldAnObject(parameter.Type)))
                    Note(source, definition, definition, parameter);
        if (node is not (InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax)
            || model.GetSymbolInfo(node).Symbol is not IMethodSymbol called) return;

        var isForItsEffect = node is InvocationExpressionSyntax made && IsForItsEffect(made) && !IsTheAnswer(made, model);
        // An extension takes what it is called on as its first parameter.
        var taking = (called.ReducedFrom ?? called).OriginalDefinition;
        // A delegate is .NET's type and the app's code.
        var isPlatform = BoundaryShape.IsPlatform(taking.ContainingType) && taking.MethodKind != MethodKind.DelegateInvoke
            // …and a configuration's section is written into the object it is bound to.
            && taking is not { Name: "Bind", ContainingType.Name: "ConfigurationBinder" };
        var first = called.ReducedFrom is null ? 0 : 1;
        if (node is InvocationExpressionSyntax call && ReceiverOf(call) is { } receiver)
        {
            if (called.ReducedFrom is not null && !isPlatform) Note(receiver, taking, taking, taking.Parameters[0]);
            // Its function is read where it is written, and it leaves the list as it was.
            else if (isPlatform && taking.Name == "ForEach" && call.ArgumentList.Arguments is [{ Expression: var each }]
                && (each is AnonymousFunctionExpressionSyntax || model.GetSymbolInfo(each).Symbol is IMethodSymbol)) return;
            else if (isForItsEffect || called.ReducedFrom is null)
                Note(receiver, isPlatform ? Named(receiver, model) : called, isForItsEffect ? null : called);
        }

        foreach (var argument in ArgumentsOf(node))
        {
            // What a member of the object answers, a text or a number, is not the object.
            if (model.GetTypeInfo(argument.Expression).Type is { } given && !IsAnObject(given)) continue;
            if (!isPlatform) Note(argument.Expression, taking, taking, ParameterOf(argument, taking, first));
            // .NET's own changes no object of the app's: it fills, or sorts, the array or the list that holds them.
            else if (isForItsEffect && IsOfThePlatform(model.GetTypeInfo(argument.Expression).Type)) Note(argument.Expression, Named(argument.Expression, model));
        }

        void Note(ExpressionSyntax on, ISymbol? reached, IMethodSymbol? called = null, IParameterSymbol? taken = null, bool isWritten = false)
        {
            // `open.Clear()`, `open[0] = …` and `_carts.ToList().Reverse()` change a list no member holds.
            if (reached is null && IsACopy(isWritten && on is ElementAccessExpressionSyntax { Expression: var list } ? list : on, model)) return;
            _work.AddRange(HeldBy(on, model)
                // `_size.Width = 3` changes the member's own value, where a call on a value runs on a copy of it.
                .Where(member => isWritten || ComponentChain.CanBeFilled(member))
                .Select(member =>
                {
                    var isTheMember = SymbolEqualityComparer.Default.Equals(reached?.OriginalDefinition, member);
                    return new HeldWork(member, method, node, called, taken, Replaces: isWritten && isTheMember, isTheMember ? null : reached);
                }));
        }
    }

    /// <summary>Each place an assignment writes: the parts of <c>(_price, _team) = …</c>, or the one it names.</summary>
    private static IEnumerable<ExpressionSyntax> PartsOf(ExpressionSyntax target) =>
        target is TupleExpressionSyntax parts ? parts.Arguments.SelectMany(part => PartsOf(part.Expression)) : [target];

    /// <summary>The property, the field or the event <paramref name="on"/> ends in: <c>Owner</c> of <c>_cart.Owner</c>, and <c>Lines</c>
    /// of <c>_cart.Lines[0]</c>. Null for a local, which names nothing of the object it holds.</summary>
    private static ISymbol? Named(ExpressionSyntax on, SemanticModel model) => model.GetSymbolInfo(on).Symbol switch
    {
        IPropertySymbol { IsIndexer: true, ContainingType: { } type } when BoundaryShape.IsPlatform(type) && on is ElementAccessExpressionSyntax element =>
            Named(element.Expression, model),
        IPropertySymbol or IFieldSymbol or IEventSymbol when model.GetSymbolInfo(on).Symbol is { } member => member,
        _ when on is ElementAccessExpressionSyntax element => Named(element.Expression, model),
        _ => null,
    };

    private static IEnumerable<ArgumentSyntax> ArgumentsOf(SyntaxNode call) => call switch
    {
        InvocationExpressionSyntax invocation => invocation.ArgumentList.Arguments,
        BaseObjectCreationExpressionSyntax { ArgumentList: { } arguments } => arguments.Arguments,
        _ => [],
    };

    private static bool IsAnObject(ITypeSymbol type) => type is { IsReferenceType: true, SpecialType: not SpecialType.System_String };

    /// <summary>Whether a value of <paramref name="type"/> is an object, or a pair or a tuple with one in it.</summary>
    private static bool MayHoldAnObject(ITypeSymbol type) =>
        IsAnObject(type) || type is INamedTypeSymbol { IsValueType: true, TypeArguments: var arguments } && arguments.Any(MayHoldAnObject);

    private static bool IsOfThePlatform(ITypeSymbol? type) => type is IArrayTypeSymbol || type is INamedTypeSymbol named && BoundaryShape.IsPlatform(named);

    /// <summary>The parameter of <paramref name="taking"/> an argument gives a value to, the call's first being its <paramref name="first"/>.</summary>
    private static IParameterSymbol? ParameterOf(ArgumentSyntax argument, IMethodSymbol taking, int first)
    {
        if (argument.NameColon is { Name.Identifier.ValueText: var name })
            return taking.Parameters.FirstOrDefault(parameter => parameter.Name == name);
        var at = first + ((BaseArgumentListSyntax)argument.Parent!).Arguments.IndexOf(argument);
        return at < taking.Parameters.Length ? taking.Parameters[at] : taking.Parameters.LastOrDefault(parameter => parameter.IsParams);
    }

    /// <summary>What a call is made on, <c>_form</c> of <c>_form?.Add("email")</c> included; null for a static method's or the component's own.</summary>
    private static ExpressionSyntax? ReceiverOf(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Expression,
        MemberBindingExpressionSyntax => call.Ancestors().OfType<ConditionalAccessExpressionSyntax>()
            .FirstOrDefault(access => access.WhenNotNull.Span.Contains(call.Span))?.Expression,
        _ => null,
    };

    /// <summary>The members that hold the object <paramref name="on"/> names, or what a collection it names holds: through a
    /// local that names one, through a property or a method of the component that answers with one, through what a query or a
    /// <c>Select</c> answers for each, and through an object made over one (<c>new Loader(_cart).Fill()</c>).</summary>
    private HashSet<ISymbol> HeldBy(ExpressionSyntax on, SemanticModel model)
    {
        var held = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var node in on.DescendantNodesAndSelf(node => node is not (BaseArgumentListSyntax or QueryExpressionSyntax) && ProjectionOf(node, model) is null))
            switch (node)
            {
                case SimpleNameSyntax name:
                    held.UnionWith(HeldByName(name, model));
                    break;
                case QueryExpressionSyntax query:
                    foreach (var clause in query.Body.Clauses.Prepend<SyntaxNode>(query.FromClause)) Name(clause, model);
                    held.UnionWith(HeldBy(query.Body switch
                    {
                        { Continuation: null, SelectOrGroup: SelectClauseSyntax select } => select.Expression,
                        { Continuation: null, SelectOrGroup: GroupClauseSyntax group } => group.GroupExpression,
                        _ => query.FromClause.Expression,
                    }, model));
                    break;
                case InvocationExpressionSyntax when ProjectionOf(node, model) is { } each:
                    NameParametersOf(each, model);
                    foreach (var answer in MadeInPlace.AnswersOf(each)) held.UnionWith(HeldBy(answer, model));
                    break;
                case BaseObjectCreationExpressionSyntax made:
                    foreach (var argument in ArgumentsOf(made))
                        if (model.GetTypeInfo(argument.Expression).Type is { } given && IsAnObject(given)) held.UnionWith(HeldBy(argument.Expression, model));
                    break;
            }

        return held;
    }

    private IEnumerable<ISymbol> HeldByName(SimpleNameSyntax name, SemanticModel model)
    {
        switch (model.GetSymbolInfo(name).Symbol)
        {
            case ILocalSymbol or IParameterSymbol or IRangeVariableSymbol when model.GetSymbolInfo(name).Symbol!.OriginalDefinition is var local:
                if (_named.TryGetValue(local, out var members)) return local is IRangeVariableSymbol && model.GetTypeInfo(name).Type is { } type && !MayHoldAnObject(type) ? [] : members;
                // A primary constructor's parameter is the component's own, as a field is.
                return local is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } made } && _chain.IndexOf(made.ContainingType) >= 0
                    ? [local] : [];
            case IPropertySymbol or IMethodSymbol when model.GetSymbolInfo(name).Symbol is { } member && _chain.IndexOf(member.ContainingType) >= 0:
                return _chain.MembersIn(name, model).Concat(AnsweredBy(member));
            default:
                return _chain.MembersIn(name, model);
        }
    }

    /// <summary>The function whose answers are what a call of .NET's answers with, one for each item: <c>_rows.Select(row => new Line(row.Name))</c>.</summary>
    private static LambdaExpressionSyntax? ProjectionOf(SyntaxNode node, SemanticModel model) =>
        node is InvocationExpressionSyntax { ArgumentList.Arguments: [.., { Expression: LambdaExpressionSyntax each }] } call
        && model.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: "Select" or "SelectMany" or "ConvertAll", ContainingType: { } declaring }
        && BoundaryShape.IsPlatform(declaring) ? each : null;

    /// <summary>The members whose objects a property or a method of the component answers with: <c>_cart</c> of <c>Current => _cart</c>.</summary>
    private HashSet<ISymbol> AnsweredBy(ISymbol member)
    {
        var held = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        if (!_following.Add(member.OriginalDefinition)) return held;
        foreach (var (answer, model) in AnswersOf(member)) held.UnionWith(HeldBy(answer, model));
        _following.Remove(member.OriginalDefinition);
        return held;
    }

    /// <summary>What a property or a method answers with, each place it does.</summary>
    private IEnumerable<(ExpressionSyntax Value, SemanticModel Model)> AnswersOf(ISymbol member)
    {
        foreach (var reference in member.OriginalDefinition.ReadDeclarations())
        {
            var declaration = reference.GetSyntax();
            if (_compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
            foreach (var answer in declaration.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or EqualsValueClauseSyntax)))
                if (answer is ReturnStatementSyntax { Expression: { } returned }) yield return (returned, model);
                else if (answer is ArrowExpressionClauseSyntax { Parent: not AccessorDeclarationSyntax { RawKind: not (int)SyntaxKind.GetAccessorDeclaration } } arrow)
                    yield return (arrow.Expression, model);
        }
    }

    /// <summary>Whether nothing reads what <paramref name="call"/> answers, through an <c>await</c> and a <c>?.</c>.</summary>
    private static bool IsForItsEffect(InvocationExpressionSyntax call)
    {
        var whole = Whole(call);
        return whole is not AssignmentExpressionSyntax && whole.Parent is ExpressionStatementSyntax or ArrowExpressionClauseSyntax;
    }

    /// <summary>Whether <paramref name="call"/> is what the method around it answers with: <c>string Told(Cart cart) => cart.Said()</c>.</summary>
    private static bool IsTheAnswer(InvocationExpressionSyntax call, SemanticModel model) =>
        Whole(call).Parent is ArrowExpressionClauseSyntax && model.GetEnclosingSymbol(call.SpanStart) is IMethodSymbol { ReturnsVoid: false } around
        && around.ReturnType is not INamedTypeSymbol { IsGenericType: false, Name: "Task" or "ValueTask" };

    private static SyntaxNode Whole(InvocationExpressionSyntax call) =>
        call.AncestorsAndSelf().TakeWhile(outer => outer is ExpressionSyntax).Last();

    /// <summary>Whether the component has <paramref name="method"/> from its own type or a base, the framework's included.</summary>
    private bool IsInherited(IMethodSymbol method)
    {
        for (var type = _chain.Types[0]; type is not null; type = type.BaseType)
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, method.ContainingType.OriginalDefinition)) return true;
        return false;
    }

    private void Write(ExpressionSyntax target, SemanticModel model)
    {
        foreach (var member in Reached(target, model))
        {
            _written.Add(member);
            if (member is IPropertySymbol { SetMethod: { } setter }) Read(setter);
        }
    }

    /// <summary>The members a write to <paramref name="target"/> reaches, a captured primary-constructor parameter among them.</summary>
    private List<ISymbol> Reached(SyntaxNode target, SemanticModel model) =>
    [
        .. _chain.MembersReachedBy(target, model),
        .. target.DescendantNodesAndSelf(node => node is not BaseArgumentListSyntax).OfType<IdentifierNameSyntax>()
            .Select(name => model.GetSymbolInfo(name).Symbol)
            .OfType<IParameterSymbol>()
            .Where(parameter => parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Constructor })
            .Select(parameter => parameter.OriginalDefinition),
    ];
}
