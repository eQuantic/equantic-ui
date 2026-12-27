using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A component that loads data is not built until it has loaded (#3117), so the frame that finds it lowers a holder whose child
/// built nothing. Whatever holds it, the page the rounds end with is the one a component with that data draws, and the
/// component is built once. Every node of the vocabulary that takes a node is tried, by its widest constructor.
/// </summary>
public class ALoaderAnywhereIsBuiltFromItsDataTests
{
    private sealed class Loader(bool loaded) : StatefulComponent, IServerPrefetch
    {
        private bool _loaded = loaded;

        public int Builds { get; private set; }

        public bool Asked { get; private set; }

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Asked = _loaded = true;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            return new Text(_loaded ? "the data" : "no data", TypeRole.BodyM);
        }
    }

    /// <summary>A node type and where in it the loader goes: a constructor parameter, or its <c>Add</c>.</summary>
    public static TheoryData<string, string> Holders()
    {
        var holders = new TheoryData<string, string>();
        foreach (var type in Nodes())
        {
            foreach (var parameter in Widest(type).GetParameters().Where(TakesANode)) holders.Add(type.Name, parameter.Name!);
            if (AddOf(type) is not null) holders.Add(type.Name, "Add");
        }

        return holders;
    }

    [Fact]
    public void TheVocabularyIsRead() => Holders().Should().HaveCountGreaterThan(40);

    [Theory]
    [MemberData(nameof(Holders))]
    public async Task WhateverHoldsIt_ItIsBuiltOnce_AndDrawnFromItsData(string holder, string slot)
    {
        var loader = new Loader(loaded: false);
        var page = Holding(holder, slot, loader);
        var host = MarkupHost.Structural(PhotonTheme.Instance);
        var drawn = "";

        var settled = await new ServerDataRounds(host).RunAsync(() =>
        {
            var scope = new ComponentExpansionScope();
            drawn = Draw(host, page, scope);
            return scope;
        }, component => component.PrefetchAsync(null!, default), maxRounds: 3);

        settled.Should().BeTrue();
        drawn.Should().Be(Draw(MarkupHost.Structural(PhotonTheme.Instance), Holding(holder, slot, new Loader(loaded: true)), new ComponentExpansionScope()));
        // One the web does not draw is never asked, and waits. The next frame of a host that lives on builds it.
        loader.Builds.Should().Be(loader.Asked ? 1 : 0);
        drawn.Contains("the data").Should().Be(loader.Asked);
        Draw(host, page, new ComponentExpansionScope());
        loader.Builds.Should().Be(1);
    }

    /// <summary>A row with no state, which a builder makes anew each time it is asked.</summary>
    private sealed class Row(Action asked) : StatelessComponent, IServerPrefetch
    {
        private string _value = "no data";

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            asked();
            _value = "the data";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => new Text(_value, TypeRole.BodyM);
    }

    /// <summary>The rounds hand an animated builder's position the same node, and the child it answered stays, so the row that
    /// loaded is the one drawn. Asked again each round, it answered a row that had not loaded, until the bound.</summary>
    [Fact]
    public async Task WhatAnAnimatedBuilderAnswers_IsAskedOnce_AndDrawnFromItsData()
    {
        var asked = 0;
        var page = new AnimatedBuilder(1, _ => new Row(() => asked++), from: 0);
        var host = MarkupHost.Structural(PhotonTheme.Instance);
        var drawn = "";

        var settled = await new ServerDataRounds(host).RunAsync(() =>
        {
            var scope = new ComponentExpansionScope();
            drawn = Draw(host, page, scope);
            return scope;
        }, component => component.PrefetchAsync(null!, default), maxRounds: 3);

        settled.Should().BeTrue();
        asked.Should().Be(1);
        drawn.Should().Contain("the data");
    }

    private static string Draw(MarkupHost host, VisualNode page, ComponentExpansionScope scope)
    {
        host.Build(page);
        var drawn = HtmlRenderer.RenderToString(host.Lower(new RenderChannels(PhotonTheme.Instance, scope)));
        host.EndFrame();
        return drawn;
    }

    private static IEnumerable<Type> Nodes() =>
        typeof(VisualNode).Assembly.GetTypes()
            .Where(type => typeof(VisualNode).IsAssignableFrom(type) && type is { IsAbstract: false, IsGenericTypeDefinition: false })
            .OrderBy(type => type.Name, StringComparer.Ordinal);

    private static ConstructorInfo Widest(Type type) =>
        type.GetConstructors().MaxBy(constructor => constructor.GetParameters().Length)!;

    private static MethodInfo? AddOf(Type type) => type.GetMethod("Add", [typeof(VisualNode)]);

    private static bool TakesANode(ParameterInfo parameter) =>
        parameter.ParameterType == typeof(VisualNode) || IsAListOfNodes(parameter.ParameterType);

    private static bool IsAListOfNodes(Type type) =>
        type == typeof(VisualNode[]) || (type.IsGenericType && type != typeof(VisualNode) && type.IsAssignableFrom(typeof(VisualNode[])));

    private static VisualNode Holding(string holder, string slot, VisualNode held)
    {
        var type = Nodes().Single(node => node.Name == holder);
        var parameters = Widest(type).GetParameters();
        if (!FactoryArguments.For(parameters, out var arguments, out var why)) throw new InvalidOperationException($"{holder}: {why}");
        foreach (var (parameter, at) in parameters.Select((parameter, at) => (parameter, at)))
        {
            // A layer is drawn while it is open.
            if (parameter.Name == "open") arguments[at] = true;
            if (parameter.ParameterType == typeof(KeyChord)) arguments[at] = new KeyChord("k");
            if (parameter.Name == slot) arguments[at] = IsAListOfNodes(parameter.ParameterType) ? new[] { held } : held;
        }

        var node = (VisualNode)Widest(type).Invoke(arguments);
        // The delegate of a layout of the app's own knows each child by the id it carries.
        if (slot == "Add") AddOf(type)!.Invoke(node, [node is CustomMultiChildLayout ? new LayoutId("held", held) : held]);
        return node;
    }
}
