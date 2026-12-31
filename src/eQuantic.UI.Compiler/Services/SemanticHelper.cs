using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Helper for deep semantic analysis of Roslyn symbols.
/// Replaces brittle string comparisons with symbol-based checks.
/// </summary>
public class SemanticHelper
{
    private readonly SemanticModel? _semanticModel;

    public SemanticHelper(SemanticModel? semanticModel)
    {
        _semanticModel = semanticModel;
    }

    /// <summary>
    /// Whether C#'s nullable flow analysis proved <paramref name="expression"/> not null where it is
    /// read, which is what a TypeScript non-null assertion may say, and only then. False where the
    /// model cannot be asked, or the compilation does not analyse nullability.
    /// </summary>
    public bool ProvedNotNull(Microsoft.CodeAnalysis.CSharp.Syntax.ExpressionSyntax expression) =>
        _semanticModel is { } model && model.SyntaxTree == expression.SyntaxTree
        && model.GetTypeInfo(expression).Nullability.FlowState == NullableFlowState.NotNull;

    /// <summary>
    /// Checks if a symbol belongs to the System namespace (or sub-namespace).
    /// </summary>
    public bool IsSystemType(ISymbol? symbol)
    {
        return IsNamespace(symbol, "System");
    }

    /// <summary>
    /// Checks if a symbol belongs to the Microsoft namespace.
    /// </summary>
    public bool IsMicrosoftType(ISymbol? symbol)
    {
        return IsNamespace(symbol, "Microsoft");
    }

    /// <summary>
    /// Checks if a symbol belongs to the eQuantic.UI namespace.
    /// </summary>
    public bool IsEquanticType(ISymbol? symbol)
    {
        return IsNamespace(symbol, "eQuantic.UI");
    }

    /// <summary>
    /// Checks if the symbol represents System.Console.
    /// </summary>
    public bool IsSystemConsole(ISymbol? symbol)
    {
        if (symbol == null) return false;
        return symbol.Name == "Console" && IsSystemType(symbol);
    }
    
    /// <summary>
    /// Checks if the symbol is part of System.Linq, whose operators read a sequence that waits for nothing: those of
    /// <c>AsyncEnumerable</c> have the same names over one an <c>await foreach</c> walks, and none crosses (#2889).
    /// </summary>
    public bool IsLinqExtension(ISymbol? symbol)
    {
        if (symbol is null or INamedTypeSymbol { Name: "AsyncEnumerable" }) return false;
        return IsNamespace(symbol, "System.Linq");
    }

    public ISymbol? GetSymbol(SyntaxNode node)
    {
        if (_symbolOverrides.TryGetValue(node, out var overridden)) return overridden;
        node = Original(node);
        if (!Knows(node)) return null;
        if (_symbols.TryGetValue(node, out var remembered)) return remembered;
        var symbol = ModelOf(node).GetSymbolInfo(node).Symbol;
        _symbols[node] = symbol;
        return symbol;
    }

    /// <summary>
    /// The constructor the arguments of <paramref name="creation"/> are laid out by: the one the call binds, or, where the
    /// model binds none, the only one that declares every parameter the call names. The runtime's own twins are bound with
    /// the library's sources beside its assemblies (<see cref="RuntimeTwins"/>), so a type of the model is there twice, and a
    /// <c>FocusNode</c> of the sources handed to the <c>Focus</c> of an assembly binds no constructor at all. Its named
    /// arguments then went out in the order written, a skipped one left out: <c>new Focus(field, focusNode: node,
    /// onFocusChange: hears)</c> handed the callback to <c>autofocus</c> (#1900).
    /// </summary>
    public IMethodSymbol? GetConstructor(BaseObjectCreationExpressionSyntax creation)
    {
        if (GetSymbol(creation) is IMethodSymbol bound) return bound;
        if (Original(creation) is not BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: var arguments } node || !Knows(node)) return null;
        var names = arguments.Select(argument => argument.NameColon?.Name.Identifier.ValueText).OfType<string>().ToList();
        if (names.Count == 0) return null;
        var naming = ModelOf(node).GetSymbolInfo(node).CandidateSymbols.OfType<IMethodSymbol>()
            .Where(candidate => names.All(name => candidate.Parameters.Any(parameter => parameter.Name == name))).ToList();
        return naming is [var only] ? only : null;
    }

    public ITypeSymbol? GetType(SyntaxNode node)
    {
        if (_typeOverrides.TryGetValue(node, out var overridden)) return overridden;
        node = Original(node);
        if (!Knows(node)) return null;
        if (_types.TryGetValue(node, out var remembered)) return remembered;
        var type = ModelOf(node).GetTypeInfo(node).Type;
        _types[node] = type;
        return type;
    }

    /// <summary>
    /// What the model already answered, for THIS model. Dispatching one node runs the gate of
    /// every candidate strategy, and the ones that share its shape each ask the same question
    /// about the same node — six model queries per distinct node, measured, five of them repeats.
    /// The answer cannot change: a helper is rebuilt whenever the model is (SetSemanticModel), the
    /// overrides are consulted BEFORE this and still win, and the key is the node the model is
    /// actually asked about — the in-tree original, after any synthetic mapping. Only nodes the
    /// model CAN answer for are remembered: a node it cannot is always null, and holding it here
    /// would keep a synthetic alive past the ClearSynthetics that exists to drop it.
    /// </summary>
    private readonly Dictionary<SyntaxNode, ISymbol?> _symbols = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SyntaxNode, ITypeSymbol?> _types = new(ReferenceEqualityComparer.Instance);

    /// <summary>The type a node is CONVERTED to (a collection expression takes its shape from its
    /// target), Original-aware and guarded.</summary>
    public ITypeSymbol? GetConvertedType(SyntaxNode node)
    {
        node = Original(node);
        return Knows(node) ? ModelOf(node).GetTypeInfo(node).ConvertedType : null;
    }

    /// <summary>
    /// The BOUND operation for a node — Roslyn's IOperation, where what the syntax does not spell
    /// out lives: whether an arithmetic is <c>checked</c>, which conversions were applied, what an
    /// operator resolved to. Original-aware and guarded like every other accessor; null where the
    /// model cannot answer, which every caller treats as "the syntax decides".
    /// </summary>
    public IOperation? GetOperation(SyntaxNode node)
    {
        if (_operationOverrides.TryGetValue(node, out var overridden)) return overridden;
        node = Original(node);
        return Knows(node) ? ModelOf(node).GetOperation(node) : null;
    }

    /// <summary>
    /// An argument of a call as bound. Roslyn gives its operation the argument's own syntax only where the value stands
    /// bare in it: in parentheses, <c>out (cell.Value)</c>, under a <c>!</c> and in a <c>checked</c>, the operation is the
    /// value's parent.
    /// </summary>
    internal IArgumentOperation? GetArgument(ArgumentSyntax argument)
    {
        if (GetOperation(argument) is IArgumentOperation bound) return bound;
        var operation = GetOperation(argument.Expression.Bare())?.Parent;
        while (operation is IConversionOperation { IsImplicit: true }) operation = operation.Parent;
        return operation as IArgumentOperation;
    }

    /// <summary>The OPERATION a synthetic node stands for, where the bound tree has one no syntax of its own
    /// spells: the receiver a guarded call is made on, which C# converts inside the tail.</summary>
    internal void MapOperation(SyntaxNode synthetic, IOperation operation) => _operationOverrides[synthetic] = operation;

    private readonly Dictionary<SyntaxNode, IOperation> _operationOverrides = new(ReferenceEqualityComparer.Instance);

    /// <summary>What a <c>foreach</c> binds to — the element type, the conversion from the element
    /// to the loop variable, the enumerator — Original-aware and guarded.</summary>
    public ForEachStatementInfo? ForEachInfo(CommonForEachStatementSyntax statement)
    {
        var node = Original(statement);
        return Knows(node) && node is CommonForEachStatementSyntax original
            ? ModelOf(original).GetForEachStatementInfo(original)
            : null;
    }

    /// <summary>What an <c>await</c> binds to: the <c>GetAwaiter</c>, an extension's included, and the awaiter's
    /// members, which the bound tree does not say. Original-aware and guarded.</summary>
    internal AwaitExpressionInfo? AwaitInfo(ExpressionSyntax expression) =>
        Original(expression) is AwaitExpressionSyntax awaited && Knows(awaited) ? ModelOf(awaited).GetAwaitExpressionInfo(awaited) : null;

    /// <summary>What a deconstruction binds to: the <c>Deconstruct</c> each level calls (none for a
    /// tuple's), and each part's own below it. For an assignment or a declaration
    /// (<c>(a, b) = p</c>, <c>var (a, b) = p</c>) and a deconstructing <c>foreach</c>; null for
    /// anything else, and where the model cannot answer. Original-aware and guarded.</summary>
    public DeconstructionInfo? GetDeconstructionInfo(SyntaxNode node)
    {
        node = Original(node);
        if (!Knows(node)) return null;
        return node switch
        {
            AssignmentExpressionSyntax assignment => ModelOf(assignment).GetDeconstructionInfo(assignment),
            ForEachVariableStatementSyntax loop => ModelOf(loop).GetDeconstructionInfo(loop),
            _ => null,
        };
    }

    /// <summary>
    /// The method a collection initializer's element is added through, its <c>Add</c> (an extension's
    /// in its static form), Original-aware and guarded: the model throws for a node a strategy rebuilt
    /// (a null-conditional's receiver, a query's clause), and an element of an initializer inside one
    /// asked it directly, so the whole module was lost to "Syntax node is not within syntax tree".
    /// </summary>
    internal IMethodSymbol? CollectionInitializerMethod(ExpressionSyntax element)
    {
        var node = Original(element);
        return Knows(node) && node is ExpressionSyntax original
            ? ModelOf(original).GetCollectionInitializerSymbolInfo(original).Symbol as IMethodSymbol
            : null;
    }

    /// <summary>The call of <see cref="CollectionInitializerMethod"/> as the bound tree holds it, with each argument C# hands the
    /// method, the ones the element leaves out among them; null where the model has none.</summary>
    internal IInvocationOperation? CollectionInitializerCall(ExpressionSyntax element)
    {
        if (Original(element) is not ExpressionSyntax { Parent: InitializerExpressionSyntax initializer } written
            || GetOperation(initializer) is not IObjectOrCollectionInitializerOperation made
            || made.Initializers.Length != initializer.Expressions.Count)
            return null;
        return made.Initializers[initializer.Expressions.IndexOf(written)] as IInvocationOperation;
    }

    /// <summary>The symbol a node DECLARES (a lambda parameter, a local), Original-aware and
    /// guarded — the model throws for a node outside its tree.</summary>
    public ISymbol? GetDeclaredSymbol(SyntaxNode node)
    {
        node = Original(node);
        return Knows(node) ? ModelOf(node).GetDeclaredSymbol(node) : null;
    }

    /// <summary>The type whose declaration holds a node, Original-aware: a node a lowering rewrote stands in no
    /// declaration of its own.</summary>
    internal INamedTypeSymbol? EnclosingType(SyntaxNode node) =>
        Original(node).Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } declaration
            ? GetDeclaredSymbol(declaration) as INamedTypeSymbol
            : null;

    /// <summary>The LINQ operator the model bound to a query clause — <c>where</c> answers Where,
    /// each <c>orderby</c> ordering answers OrderBy/OrderByDescending/ThenBy/ThenByDescending,
    /// <c>select</c>/<c>group…by</c> answer Select/GroupBy. Null where the model has no answer —
    /// including the DEGENERATE final <c>select x</c> after other clauses, which C# elides, so a
    /// null here is a lowering decision, not just ignorance. Original-aware: the clauses of a
    /// query nested inside another rewrite still answer.</summary>
    public IMethodSymbol? QueryOperator(SyntaxNode clauseOrOrdering)
    {
        clauseOrOrdering = Original(clauseOrOrdering);
        if (!Knows(clauseOrOrdering)) return null;
        return clauseOrOrdering switch
        {
            OrderingSyntax ordering => ModelOf(ordering).GetSymbolInfo(ordering).Symbol as IMethodSymbol,
            SelectOrGroupClauseSyntax selectOrGroup =>
                ModelOf(selectOrGroup).GetSymbolInfo(selectOrGroup).Symbol as IMethodSymbol,
            QueryClauseSyntax clause =>
                ModelOf(clause).GetQueryClauseInfo(clause).OperationInfo.Symbol as IMethodSymbol,
            _ => null,
        };
    }

    /// <summary>Whether the model can answer for this node — directly, or through its in-tree
    /// original. This is what "in-tree" means once rewriting is in play: a rewritten copy of an
    /// in-tree node is as known as the node it copies.</summary>
    public bool KnowsOrMapped(SyntaxNode node) => Knows(Original(node));

    /// <summary>A TYPE answer for a node that has no original — the `$r` receiver placeholder the
    /// null-conditional path introduces stands for a value whose type the model knows.</summary>
    public void MapType(SyntaxNode synthetic, ITypeSymbol? type)
    {
        if (type is not null) _typeOverrides[synthetic] = type;
    }

    private readonly Dictionary<SyntaxNode, ITypeSymbol> _typeOverrides = new(ReferenceEqualityComparer.Instance);

    /// <summary>A SYMBOL answer for a synthetic node standing in for a binding the model made
    /// SOMEWHERE ELSE — the query-syntax lowering builds <c>xs.Where(x => …)</c> invocations whose
    /// operator the model bound to the query CLAUSE, not to any invocation node.</summary>
    public void MapSymbol(SyntaxNode synthetic, ISymbol? symbol)
    {
        if (symbol is not null) _symbolOverrides[synthetic] = symbol;
    }

    private readonly Dictionary<SyntaxNode, ISymbol> _symbolOverrides = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The in-tree node a SYNTHETIC node stands for, or the node itself. A strategy that rewrites
    /// syntax (the null-conditional path turns <c>a?.M(x)</c> into <c>$n0.M(x)</c> so every other
    /// strategy can translate it) registers the correspondence here, and the model keeps
    /// answering for the rewritten nodes — symbols, types, the lambda parameters inside their
    /// arguments — instead of falling back to name heuristics. Chased to a fixpoint: a rewrite OF
    /// a rewrite (a query nested in a query's source, a <c>?.</c> inside a <c>?.</c>) still lands
    /// on the in-tree node.
    /// </summary>
    public SyntaxNode Original(SyntaxNode node)
    {
        while (_originals.TryGetValue(node, out var original)) node = original;
        return node;
    }

    private readonly Dictionary<SyntaxNode, SyntaxNode> _originals = new(ReferenceEqualityComparer.Instance);

    /// <summary>Registers a rewritten node as standing for an in-tree one.</summary>
    public void MapSynthetic(SyntaxNode synthetic, SyntaxNode original)
    {
        if (!ReferenceEquals(synthetic, original)) _originals[synthetic] = original;
    }

    /// <summary>Drops the synthetic correspondences of the previous emission.</summary>
    public void ClearSynthetics()
    {
        _originals.Clear();
        _typeOverrides.Clear();
        _symbolOverrides.Clear();
        _operationOverrides.Clear();
        _speculated.Clear();
    }

    /// <summary>
    /// Whether the model can be ASKED about this node DIRECTLY. Roslyn throws for a node from
    /// another tree, so a rewritten node is never handed to the model as-is — the symbol and type
    /// accessors above translate it to its in-tree original first (see <see cref="Original"/>);
    /// a rewritten node with no original is honestly "don't know", which every strategy handles.
    /// </summary>
    public bool Knows(SyntaxNode node) =>
        _semanticModel is not null
        && (ReferenceEquals(node.SyntaxTree, _semanticModel.SyntaxTree) || _speculated.ContainsKey(node.SyntaxTree));

    /// <summary>
    /// C#'s flow graph of the function <paramref name="body"/> is the body of, a method's, an accessor's, an operator's or a local
    /// function's, or of the one a strategy's copy stands for. The graph of a function written inside another is asked of the
    /// other's. Null where the file's model cannot be asked.
    /// </summary>
    internal ControlFlowGraph? FlowOf(BlockSyntax body)
    {
        if (Original(body).Parent is not { } declaration || _semanticModel is not { } model
            || !ReferenceEquals(declaration.SyntaxTree, model.SyntaxTree) || model.GetOperation(declaration) is not { } operation)
            return null;

        var around = new Stack<IOperation>();
        for (; operation.Parent is { } outer; operation = outer)
            if (operation is ILocalFunctionOperation or IAnonymousFunctionOperation) around.Push(operation);

        var graph = operation switch
        {
            IMethodBodyOperation method => ControlFlowGraph.Create(method),
            IConstructorBodyOperation constructor => ControlFlowGraph.Create(constructor),
            IBlockOperation block => ControlFlowGraph.Create(block),
            IFieldInitializerOperation field => ControlFlowGraph.Create(field),
            IPropertyInitializerOperation property => ControlFlowGraph.Create(property),
            _ => null,
        };
        while (graph is not null && around.TryPop(out var inner))
            graph = inner is ILocalFunctionOperation { Symbol: var local }
                ? graph.LocalFunctions.Contains(local, SymbolEqualityComparer.Default) ? graph.GetLocalFunctionControlFlowGraph(local) : null
                : graph.Blocks.SelectMany(block => block.BranchValue is { } value ? block.Operations.Append(value) : block.Operations)
                    .SelectMany(run => run.DescendantsAndSelf()).OfType<IFlowAnonymousFunctionOperation>()
                    .FirstOrDefault(lambda => ReferenceEquals(lambda.Syntax, inner.Syntax)) is { } written
                    ? graph.GetAnonymousFunctionControlFlowGraph(written)
                    : null;
        return graph;
    }

    /// <summary>The model that answers for <paramref name="node"/>: the one a tree was speculated in
    /// (<see cref="Speculate"/>), and the file's otherwise.</summary>
    private SemanticModel ModelOf(SyntaxNode node) =>
        _speculated.TryGetValue(node.SyntaxTree, out var speculated) ? speculated : _semanticModel!;

    /// <summary>
    /// Has <paramref name="model"/> answer for the nodes of <paramref name="root"/>'s tree, which a strategy
    /// SPECULATED at a place in the file (<c>SemanticModelExtensions.TryGetSpeculativeSemanticModel</c>): the
    /// call a method group stands for, bound where the group is written, so the strategies that translate
    /// it ask the bound call (its operation, its arguments, their conversions) as they ask any other
    /// (#839). Dropped with the synthetic correspondences.
    /// </summary>
    internal void Speculate(SyntaxNode root, SemanticModel model) => _speculated[root.SyntaxTree] = model;

    private readonly Dictionary<SyntaxTree, SemanticModel> _speculated = new();

    /// <summary>
    /// The compile-time constant value of an expression (an enum member, a literal, a <c>const</c>), or
    /// <c>false</c> when it isn't a constant. Used to constant-fold enum↔int casts so the common case emits
    /// a literal instead of a runtime lookup.
    /// </summary>
    public bool TryGetConstantValue(SyntaxNode node, out object? value)
    {
        value = null;
        node = Original(node);
        if (!Knows(node)) return false;
        var constant = ModelOf(node).GetConstantValue(node);
        if (!constant.HasValue) return false;
        value = constant.Value;
        return value != null;
    }

    /// <summary>What the variables of <paramref name="code"/>, an expression or a statement of the file, are read and written
    /// by, or null where the model cannot say. Kept: each write into a value asks it of the whole member it is in.</summary>
    internal DataFlowAnalysis? FlowOf(SyntaxNode code)
    {
        code = Original(code);
        if (_semanticModel is null || !ReferenceEquals(code.SyntaxTree, _semanticModel.SyntaxTree)) return null;
        if (_flows.TryGetValue(code, out var known)) return known;
        return _flows[code] = Analyzed(code);
    }

    private readonly Dictionary<SyntaxNode, DataFlowAnalysis?> _flows = new(ReferenceEqualityComparer.Instance);

    private DataFlowAnalysis? Analyzed(SyntaxNode code)
    {
        var flow = code switch
        {
            ExpressionSyntax expression => _semanticModel!.AnalyzeDataFlow(expression),
            StatementSyntax statement => _semanticModel!.AnalyzeDataFlow(statement),
            _ => null,
        };
        return flow is { Succeeded: true } ? flow : null;
    }

    /// <summary>Whether the expression is the constant null — <c>null</c>, or a reference type's
    /// <c>default</c>, cast or not — which <see cref="TryGetConstantValue"/> answers as no constant.</summary>
    public bool IsNullConstant(SyntaxNode node)
    {
        node = Original(node);
        return Knows(node) && ModelOf(node).GetConstantValue(node) is { HasValue: true, Value: null };
    }

    // The LINQ name-gate moved to ConversionContext.IsLinqMethod: whether a NAME may decide is a
    // policy question (CanGuess — authoritative model or not), and policy lives on the context.

    public bool IsStatic(SyntaxNode node)
    {
        var symbol = GetSymbol(node);
        return symbol?.IsStatic ?? false;
    }

    private bool IsNamespace(ISymbol? symbol, string namespaceStart)
    {
        if (symbol == null) return false;

        var containingNamespace = symbol.ContainingNamespace;
        if (containingNamespace == null) return false;

        var fullNamespace = containingNamespace.ToDisplayString();
        if (fullNamespace.StartsWith("global::")) fullNamespace = fullNamespace.Substring(8);
        
        // Exact match or starts with namespace. (e.g. System or System.Collections)
        return fullNamespace == namespaceStart || fullNamespace.StartsWith(namespaceStart + ".");
    }
}
