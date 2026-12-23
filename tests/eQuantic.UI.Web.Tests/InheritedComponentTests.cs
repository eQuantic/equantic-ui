using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Inherited components on the element engine (docs/ELEMENT-TREE-PLAN.md, 3.3 and 3.4, #1095): a value a
/// subtree reads through <see cref="ComponentContext.DependOn{T}"/> builds again the components that read
/// it when it changes, in the same frame, and nothing else; a stateful one hears it first; and the
/// frame's own values (the theme, the density, the type scale) are read the same way.
/// </summary>
public class InheritedComponentTests
{
    private static readonly ComponentContext Comfortable = new(PhotonTheme.Instance);
    private static readonly ComponentContext Compact = new(PhotonTheme.Instance, density: Density.Compact);

    private static Element Frame(BuildOwner owner, VisualNode root, bool rebuildAll = false, ComponentContext? context = null)
    {
        var element = owner.Build(root, context ?? Comfortable, 400f, rebuildAll);
        owner.EndFrame();
        return element;
    }

    /// <summary>A value an app hands its subtree.</summary>
    private sealed class Score(int value, VisualNode child) : InheritedComponent(child)
    {
        public int Value { get; } = value;

        protected internal override bool UpdateShouldNotify(InheritedComponent old) => ((Score)old).Value != Value;
    }

    /// <summary>Another value, which a lookup for a <see cref="Score"/> passes over.</summary>
    private sealed class Caption(string text, VisualNode child) : InheritedComponent(child)
    {
        public string Text { get; } = text;

        protected internal override bool UpdateShouldNotify(InheritedComponent old) => ((Caption)old).Text != Text;
    }

    private sealed class Log
    {
        public List<string> Entries { get; } = new();

        public int Count(string entry) => Entries.Count(e => e == entry);
    }

    /// <summary>Reads the score through DependOn, so it builds when the score changes.</summary>
    private sealed class Reader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var score = context.DependOn<Score>();
            log.Entries.Add($"reader {score?.Value}");
            return new Text($"{score?.Value}", TypeRole.BodyM);
        }
    }

    /// <summary>Reads the score once, through Find.</summary>
    private sealed class Glance(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"glance {context.Find<Score>()?.Value}");
            return new Text("glance", TypeRole.BodyM);
        }
    }

    /// <summary>Reads nothing a subtree or a frame holds.</summary>
    private sealed class Bystander(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add("bystander");
            return new Text("bystander", TypeRole.BodyM);
        }
    }

    /// <summary>A stateful dependent, which says when it heard that a dependency changed.</summary>
    private sealed class Listener(Log log) : StatefulComponent
    {
        protected override void OnDependenciesChanged() => log.Entries.Add("changed");

        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"listener {context.DependOn<Score>()?.Value}");
            return new Text("listener", TypeRole.BodyM);
        }
    }

    /// <summary>
    /// Holds a score over a subtree it builds ONCE, as Flutter's dependents are found: the score's
    /// position gets a new value and the same child, so only what reads the value can build again.
    /// </summary>
    private sealed class Holder(VisualNode child) : StatefulComponent
    {
        private int _value = 1;

        public bool Shown { get; private set; } = true;

        public void Set(int value) => SetState(() => _value = value);

        public void Hide() => SetState(() => Shown = false);

        public override VisualNode Build(ComponentContext context) =>
            new Score(_value, Shown ? child : new Text("gone", TypeRole.BodyM));
    }

    [Fact]
    public void ADependent_BuildsAgainWhenItsValueChanges_AndNothingBesideItDoes()
    {
        var log = new Log();
        var holder = new Holder(new Column { new Reader(log), new Bystander(log), new Glance(log) });
        var owner = new ComponentBoundary().Owner();
        Frame(owner, holder, rebuildAll: true);
        log.Entries.Should().Equal("reader 1", "bystander", "glance 1");

        log.Entries.Clear();
        holder.Set(2);
        Frame(owner, holder);

        log.Entries.Should().Equal(["reader 2"],
            "the reader depends on the score, and the bystander and the glance, which read it once, do not");
    }

    [Fact]
    public void AValueThatSaysNothingChanged_BuildsNoDependent()
    {
        var log = new Log();
        var holder = new Holder(new Reader(log));
        var owner = new ComponentBoundary().Owner();
        Frame(owner, holder, rebuildAll: true);

        log.Entries.Clear();
        holder.Set(1);
        Frame(owner, holder);

        log.Entries.Should().BeEmpty("UpdateShouldNotify answered false");
    }

    [Fact]
    public void AStatefulDependent_HearsTheChangeBeforeItBuilds()
    {
        var log = new Log();
        var holder = new Holder(new Listener(log));
        var owner = new ComponentBoundary().Owner();
        Frame(owner, holder, rebuildAll: true);
        log.Entries.Should().Equal("listener 1");

        log.Entries.Clear();
        holder.Set(3);
        Frame(owner, holder);

        log.Entries.Should().Equal("changed", "listener 3");
    }

    [Fact]
    public void ALookup_FindsTheNearestOfItsType_PassingOverAnyOther()
    {
        var log = new Log();
        var owner = new ComponentBoundary().Owner();
        Frame(owner, new Score(1, new Caption("inner", new Score(2, new Caption("innermost", new Reader(log))))), rebuildAll: true);

        log.Entries.Should().Equal("reader 2");
    }

    [Fact]
    public void ADependentThatLeft_IsNotBuiltWhenTheValueChanges()
    {
        var log = new Log();
        var holder = new Holder(new Reader(log));
        var owner = new ComponentBoundary().Owner();
        Frame(owner, holder, rebuildAll: true);

        holder.Hide();
        Frame(owner, holder);
        log.Entries.Clear();
        holder.Set(5);
        Frame(owner, holder);

        log.Entries.Should().BeEmpty("the reader's position left the tree with its dependency");
    }

    /// <summary>Holds a score INSIDE an overlay's layer, over a subtree it builds once: the score
    /// changes in the frame the realizer shows the layer, after the frame's build phase ended.</summary>
    private sealed class LayerHolder(VisualNode child) : StatefulComponent
    {
        private int _value = 1;

        public void Set(int value) => SetState(() => _value = value);

        public override VisualNode Build(ComponentContext context) => new Overlay(new Score(_value, child));
    }

    /// <summary>A frame as a realizer draws it: the build phase, then the layer shown, which is where
    /// the log is read, before the frame ends.</summary>
    private static List<string> FrameShowingTheLayer(BuildOwner owner, VisualNode root, Log log, bool rebuildAll = false)
    {
        var element = owner.Build(root, Comfortable, 400f, rebuildAll);
        // The overlay is the root's first child in both trees here.
        var overlay = (NodeElement)element.ChildAt(0)!;
        overlay.ShowDeferred(((Overlay)overlay.Configuration).Child);
        var built = log.Entries.ToList();
        owner.EndFrame();
        return built;
    }

    /// <summary>#1413: a value inside an overlay's layer that changes in the frame the layer shows
    /// builds its dependent in that frame, so the layer never paints the old value.</summary>
    [Fact]
    public void ADependentInsideALayer_BuildsInTheFrameItsValueChanges()
    {
        var log = new Log();
        var holder = new LayerHolder(new Column { new Reader(log), new Bystander(log) });
        var owner = new ComponentBoundary().Owner();
        FrameShowingTheLayer(owner, holder, log, rebuildAll: true).Should().Equal("reader 1", "bystander");

        log.Entries.Clear();
        holder.Set(2);

        FrameShowingTheLayer(owner, holder, log).Should().Equal(["reader 2"],
            "the layer shows the new score in this frame, so its reader builds before the layer is laid out, and the bystander does not");
        owner.HasDirty.Should().BeFalse("nothing is left for a frame after it");
    }

    /// <summary>The value changes while the layer's own marked positions build: a stateful holder
    /// inside the layer, set before the frame, hands its score a new value in BuildDeferred itself.</summary>
    [Fact]
    public void ADependentMarkedWhileALayerBuilds_BuildsInTheSameFrame()
    {
        var log = new Log();
        var holder = new Holder(new Column { new Reader(log) });
        // The column keeps the walk that shows the layer from reaching the holder, so it builds in
        // BuildDeferred's own list, and the reader is marked while that list is being built.
        var root = new Column { new Overlay(new Column { holder }) };
        var owner = new ComponentBoundary().Owner();
        FrameShowingTheLayer(owner, root, log, rebuildAll: true).Should().Equal("reader 1");

        log.Entries.Clear();
        holder.Set(2);

        FrameShowingTheLayer(owner, root, log).Should().Equal(["reader 2"],
            "the holder builds when the layer shows, and the reader its new score marks builds behind it");
        owner.HasDirty.Should().BeFalse("nothing is left for a frame after it");
    }

    /// <summary>A reader under a layer inside the layer waits for its own: the outer layer's
    /// BuildDeferred passes it over, and the inner one, shown after it, builds it in the same frame.</summary>
    [Fact]
    public void ADependentInALayerInsideTheLayer_BuildsWhenItsOwnLayerShows()
    {
        var log = new Log();
        var holder = new LayerHolder(new Column { new Overlay(new Column { new Reader(log) }) });
        var owner = new ComponentBoundary().Owner();

        List<string> Draw(bool rebuildAll, out List<string> afterOuter)
        {
            var outer = (NodeElement)owner.Build(holder, Comfortable, 400f, rebuildAll).ChildAt(0)!;
            // The outer layer's score, then its column, then the inner overlay.
            var inner = (NodeElement)outer.ShowDeferred(((Overlay)outer.Configuration).Child).ChildAt(0)!.ChildAt(0)!;
            afterOuter = log.Entries.ToList();
            inner.ShowDeferred(((Overlay)inner.Configuration).Child);
            var built = log.Entries.ToList();
            owner.EndFrame();
            return built;
        }

        Draw(rebuildAll: true, out _).Should().Equal("reader 1");

        log.Entries.Clear();
        holder.Set(2);

        Draw(rebuildAll: false, out var afterOuter).Should().Equal(["reader 2"], "its own layer shows in this frame");
        afterOuter.Should().BeEmpty("the outer layer does not build it with the inner layer's old configuration");
        owner.HasDirty.Should().BeFalse("nothing is left for a frame after it");
    }

    [Fact]
    public void AContextWithNoPosition_FindsNoInheritedValue()
    {
        Comfortable.DependOn<Score>().Should().BeNull("a context made outside any tree, as an email's, has no position to look up from");
        Comfortable.Find<Score>().Should().BeNull();
    }

    /// <summary>Reads the density, which a frame hands every build.</summary>
    private sealed class DensityReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"density {context.Density}");
            return new Text("density", TypeRole.BodyM);
        }
    }

    [Fact]
    public void ADensityChange_BuildsWhatReadsIt_AndNothingElse()
    {
        var log = new Log();
        var root = new Column { new DensityReader(log), new Bystander(log) };
        var owner = new ComponentBoundary().Owner();
        Frame(owner, root, rebuildAll: true, context: Comfortable);
        log.Entries.Should().Equal("density Comfortable", "bystander");

        log.Entries.Clear();
        Frame(owner, root, context: Compact);

        log.Entries.Should().Equal(["density Compact"],
            "a density switch rebuilt every component until the components that read it were known");
    }

    /// <summary>A frame built with less motion asked for (#499).</summary>
    private static readonly ComponentContext Still = new(PhotonTheme.Instance, reducedMotion: true);

    /// <summary>Reads the request for less motion, which a frame hands every build.</summary>
    private sealed class MotionReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"motion {context.ReducedMotion}");
            return new Text("motion", TypeRole.BodyM);
        }
    }

    /// <summary>A stateful reader of the request for less motion, which says when it heard it changed.</summary>
    private sealed class MotionListener(Log log) : StatefulComponent
    {
        protected override void OnDependenciesChanged() => log.Entries.Add("changed");

        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"listener {context.ReducedMotion}");
            return new Text("listener", TypeRole.BodyM);
        }
    }

    /// <summary>
    /// A frame that hands the other answer for less motion builds again what read it, a stateful one
    /// hearing it first, and nothing else (#499): a clock that rests under the setting starts or stops
    /// without a component that read nothing of the frame building with it.
    /// </summary>
    [Fact]
    public void AReducedMotionChange_BuildsWhatReadsIt_AndNothingElse()
    {
        var log = new Log();
        var root = new Column { new MotionReader(log), new MotionListener(log), new Bystander(log) };
        var owner = new ComponentBoundary().Owner();
        Frame(owner, root, rebuildAll: true, context: Comfortable);
        log.Entries.Should().Equal("motion False", "listener False", "bystander");

        log.Entries.Clear();
        Frame(owner, root, context: Still);

        log.Entries.Should().Equal(["motion True", "changed", "listener True"],
            "the readers build with the new answer, the stateful one told first, and the bystander does not");

        log.Entries.Clear();
        Frame(owner, root, context: new ComponentContext(PhotonTheme.Instance, reducedMotion: true));

        log.Entries.Should().BeEmpty("a new frame with the same answer builds none of its readers");
    }

    /// <summary>Keeps what the request for less motion answered where it stands.</summary>
    private sealed class MotionKeeper(Log log, string name) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"{name} {context.ReducedMotion}");
            return new Text(name, TypeRole.BodyM);
        }
    }

    /// <summary>
    /// A theme over a subtree and an <see cref="InFlow"/> change what their subtree reads of the tree, never
    /// the frame's answer for less motion: a reader under either reads the frame's (#499).
    /// </summary>
    [Fact]
    public void UnderAThemeAndUnderAnInFlow_AReaderReadsTheFramesAnswer()
    {
        var log = new Log();
        var other = new PhotonTheme();
        var owner = new ComponentBoundary().Owner();
        Frame(owner, new Column
        {
            new Theme(other, new MotionKeeper(log, "themed")),
            new InFlow(new MotionKeeper(log, "in flow")),
        }, rebuildAll: true, context: Still);

        log.Entries.Should().Equal("themed True", "in flow True");
    }

    /// <summary>Reads the route, which a frame hands every build.</summary>
    private sealed class RouteReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"slug {context.Route.Param("slug")}");
            return new Text("route", TypeRole.BodyM);
        }
    }

    private static ComponentContext Routed(string slug) => new(PhotonTheme.Instance,
        route: new RouteValues(new Dictionary<string, string> { ["slug"] = slug }, null, $"/docs/{slug}"));

    /// <summary>
    /// A navigation within one page type builds what read the route and nothing else (#1395): the route
    /// is the frame's, as the theme is, and its readers are kept apart from the theme's, so neither a
    /// reader of the density nor a component that read nothing builds again.
    /// </summary>
    [Fact]
    public void ARouteChange_BuildsWhatReadsIt_AndNothingElse()
    {
        var log = new Log();
        var root = new Column { new RouteReader(log), new DensityReader(log), new Bystander(log) };
        var owner = new ComponentBoundary().Owner();
        Frame(owner, root, rebuildAll: true, context: Routed("first"));
        log.Entries.Should().Equal("slug first", "density Comfortable", "bystander");

        log.Entries.Clear();
        Frame(owner, root, context: Routed("second"));

        log.Entries.Should().Equal(["slug second"], "the route has readers of its own");
    }

    /// <summary>
    /// A frame is a new context every time a host draws, and the route it hands is the one the host
    /// holds until a navigation: a new frame with the same route builds none of the route's readers.
    /// </summary>
    [Fact]
    public void ANewFrameWithTheSameRoute_BuildsNoReaderOfTheRoute()
    {
        var log = new Log();
        var root = new Column { new RouteReader(log), new Bystander(log) };
        var route = new RouteValues(new Dictionary<string, string> { ["slug"] = "same" }, null, "/docs/same");
        var owner = new ComponentBoundary().Owner();
        Frame(owner, root, rebuildAll: true, context: new ComponentContext(PhotonTheme.Instance, route: route));

        log.Entries.Clear();
        Frame(owner, root, context: new ComponentContext(PhotonTheme.Instance, route: route));

        log.Entries.Should().BeEmpty("the frame is new and its route is not");
    }

    /// <summary>A frame's context answers the route it was handed, and an empty one when none was.</summary>
    [Fact]
    public void AFramesContext_AnswersTheRouteItWasHanded()
    {
        Routed("doc").Route.Param("slug").Should().Be("doc");
        new ComponentContext(PhotonTheme.Instance).Route.Should().BeSameAs(RouteValues.Empty);
    }

    /// <summary>Says which theme it draws in.</summary>
    private sealed class ThemeReader(Log log, string name, IAppTheme other) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"{name} {(ReferenceEquals(context.Theme, other) ? "other" : "frame")}");
            return new Text(name, TypeRole.BodyM);
        }
    }

    /// <summary>Holds a theme over a subtree its parent handed it.</summary>
    private sealed class ThemeHolder(IAppTheme first, VisualNode child) : StatefulComponent
    {
        private IAppTheme _theme = first;

        public void Set(IAppTheme theme) => SetState(() => _theme = theme);

        public override VisualNode Build(ComponentContext context) => new Theme(_theme, child);
    }

    /// <summary>
    /// A component under a <see cref="Theme"/> draws in its theme, and one beside it in the frame's
    /// (#1395): the vocabulary's own inherited value, which a part of the screen drawn in another theme
    /// wraps itself in (#1387).
    /// </summary>
    [Fact]
    public void ASubtreeUnderItsOwnTheme_DrawsInIt_AndOneBesideItInTheFrames()
    {
        var log = new Log();
        var other = new PhotonTheme();
        var owner = new ComponentBoundary().Owner();

        Frame(owner, new Column { new Theme(other, new ThemeReader(log, "inside", other)), new ThemeReader(log, "beside", other) },
            rebuildAll: true);

        log.Entries.Should().Equal("inside other", "beside frame");
    }

    /// <summary>A new theme over a subtree builds the components that read it there, and nothing else.</summary>
    [Fact]
    public void ANewThemeOverASubtree_BuildsWhatReadsIt_AndNothingElse()
    {
        var log = new Log();
        var other = new PhotonTheme();
        var holder = new ThemeHolder(PhotonTheme.Instance, new Column { new ThemeReader(log, "reader", other), new Bystander(log) });
        var owner = new ComponentBoundary().Owner();
        var root = Frame(owner, new Column { holder }, rebuildAll: true);
        log.Entries.Should().Equal("reader frame", "bystander");

        log.Entries.Clear();
        ((ThemeHolder)((ComponentElement)root.ChildAt(0)!).Component).Set(other);
        Frame(owner, new Column { holder });

        log.Entries.Should().Equal(["reader other"], "the theme's dependents build, and a bystander does not");
    }

    /// <summary>Keeps the context it was handed, as a handler does.</summary>
    private sealed class Keeper : StatelessComponent
    {
        public ComponentContext? Context { get; private set; }

        public override VisualNode Build(ComponentContext context)
        {
            Context = context;
            return new Text($"{context.InFlow}", TypeRole.BodyM);
        }
    }

    [Fact]
    public void ANavigator_SendsADestinationToTheHostOfItsTree()
    {
        var keeper = new Keeper();
        var owner = new ComponentBoundary().Owner();
        var sent = new List<string>();
        owner.NavigationRequested = sent.Add;
        Frame(owner, keeper, rebuildAll: true);

        Navigator.Of(keeper.Context!).Go("/orders");
        Navigator.Of(keeper.Context!).Go("");
        Navigator.Of(Comfortable).Go("/nowhere");

        sent.Should().Equal(["/orders"], "an empty destination goes nowhere, and a context with no position has no host");
    }

    [Fact]
    public void InFlow_IsReadFromThePosition()
    {
        var inside = new Keeper();
        var outside = new Keeper();
        var owner = new ComponentBoundary().Owner();
        Frame(owner, new Column { new InFlow(inside), outside }, rebuildAll: true);

        inside.Context!.InFlow.Should().BeTrue();
        outside.Context!.InFlow.Should().BeFalse();
    }
}
