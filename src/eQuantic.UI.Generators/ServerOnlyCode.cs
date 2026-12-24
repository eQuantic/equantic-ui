using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>
/// The code of a component that runs on the server alone: its <c>PrefetchAsync</c>, what it marks <c>[ServerOnly]</c>,
/// and the private members only those reach, which the browser is written and never calls. A private member the browser's
/// code reaches too is the browser's, and so is one anybody else can call. The browser's code is whatever else the
/// component is written with: its other methods, its constructors and initializers, and the types inside it.
/// </summary>
internal sealed class ServerOnlyCode
{
    private const string PrefetchInterface = "eQuantic.UI.Primitives.IServerPrefetch";

    private readonly INamedTypeSymbol _component;
    private readonly Compilation _compilation;
    private readonly CancellationToken _token;
    private readonly List<IMethodSymbol> _methods = new();
    private readonly Dictionary<ISymbol, IReadOnlyList<IReadOnlyList<IOperation>>> _bodies = new(SymbolEqualityComparer.Default);

    public ServerOnlyCode(INamedTypeSymbol component, Compilation compilation, CancellationToken token)
    {
        (_component, _compilation, _token) = (component, compilation, token);
        for (var type = component; type is not null && type.IsDeclaredIn(compilation); type = type.BaseType)
            _methods.AddRange(type.GetMembers().OfType<IMethodSymbol>().Where(method => !method.IsImplicitlyDeclared));
    }

    /// <summary>The operations of each body, whole.</summary>
    public IEnumerable<IReadOnlyList<IOperation>> Bodies()
    {
        var marked = _methods.Where(RunsOnlyOnTheServer).ToList();
        var server = Reached(marked);
        if (server.Count > marked.Count)
            server.ExceptWith(Reached(_methods.Where(method => RunsInTheBrowser(method) && !marked.Contains(method, SymbolEqualityComparer.Default))
                .Concat(CodeOfNoMethod().SelectMany(Answering)).ToList()));
        server.UnionWith(marked);
        return _methods.Where(server.Contains).SelectMany(BodiesOf);
    }

    private bool RunsOnlyOnTheServer(IMethodSymbol method) =>
        HostHandRule.IsServerOnly(method)
        || _component.AllInterfaces.FirstOrDefault(contract => contract.ToDisplayString() == PrefetchInterface) is { } prefetch
            && prefetch.GetMembers().Any(member =>
                _component.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation && Answers(method, implementation));

    /// <summary>Whether something but the component's own private code runs <paramref name="method"/> in the browser: any
    /// other class may call it, under its own name or an interface's, or it makes the component. A server action's body
    /// does not cross.</summary>
    private static bool RunsInTheBrowser(IMethodSymbol method) =>
        (method.DeclaredAccessibility != Accessibility.Private || !method.ExplicitInterfaceImplementations.IsEmpty
            || method.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor)
        && !method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "ServerActionAttribute" or "ServerAction");

    /// <summary>What the component is written with outside its methods: an initializer, and all of a type inside it, which
    /// may call its private members.</summary>
    private IEnumerable<IOperation> CodeOfNoMethod()
    {
        var methods = new HashSet<SyntaxNode>(_methods.SelectMany(method => method.SourceIn(_compilation)).Select(source => source.GetSyntax(_token)));
        for (var type = _component; type is not null && type.IsDeclaredIn(_compilation); type = type.BaseType)
            foreach (var declaration in type.SourceIn(_compilation))
            {
                var syntax = declaration.GetSyntax(_token);
                var model = _compilation.GetSemanticModel(syntax.SyntaxTree);
                foreach (var node in syntax.DescendantNodes(node => node == syntax || (!methods.Contains(node) && model.GetOperation(node, _token) is null)))
                    if (!methods.Contains(node) && model.GetOperation(node, _token) is { } code)
                        foreach (var operation in code.DescendantsAndSelf()) yield return operation;
            }
    }

    /// <summary>The component's methods that <paramref name="operation"/> may run.</summary>
    private IEnumerable<IMethodSymbol> Answering(IOperation operation) =>
        Called(operation).SelectMany(called => _methods.Where(one => Answers(one, called)));

    /// <summary>Whether a call of <paramref name="called"/> on the component may run <paramref name="method"/>: it is the one,
    /// or it overrides it.</summary>
    private static bool Answers(IMethodSymbol method, IMethodSymbol called)
    {
        for (var at = method; at is not null; at = at.OverriddenMethod)
            if (SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, called.OriginalDefinition)) return true;
        return false;
    }

    /// <summary>The members <paramref name="roots"/> run, themselves included.</summary>
    private HashSet<ISymbol> Reached(IEnumerable<IMethodSymbol> roots)
    {
        var reached = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var next = new Stack<IMethodSymbol>(roots);
        while (next.Count > 0)
        {
            var method = next.Pop();
            if (!reached.Add(method)) continue;
            foreach (var answer in BodiesOf(method).SelectMany(body => body).SelectMany(Answering)) next.Push(answer);
        }
        return reached;
    }

    private static IEnumerable<IMethodSymbol> Called(IOperation operation) => operation switch
    {
        IInvocationOperation { TargetMethod: var target } => [target],
        IMethodReferenceOperation { Method: var target } => [target],
        IPropertyReferenceOperation { Property: var property } => new[] { property.GetMethod, property.SetMethod }.OfType<IMethodSymbol>(),
        _ => [],
    };

    private IReadOnlyList<IReadOnlyList<IOperation>> BodiesOf(IMethodSymbol method)
    {
        if (_bodies.TryGetValue(method, out var known)) return known;
        var bodies = new List<IReadOnlyList<IOperation>>();
        foreach (var declaration in method.SourceIn(_compilation))
        {
            var syntax = declaration.GetSyntax(_token);
            if (_compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax, _token) is { } body)
                bodies.Add(body.DescendantsAndSelf().ToList());
        }
        return _bodies[method] = bodies;
    }
}
