using System.Reflection;
using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// The ONE stage every probe starts from (#2527), and <see cref="With"/>, the stage with one member changed.
/// <para>
/// A member drawn from <c>default</c> often shows nothing by itself: a border's colour with no width, a blur with
/// nothing behind it, a hover with no pointer. So the stage is a box of a stated width (its height hugging what it holds),
/// with padding, a border of a width, a radius, a translucent background and an elevation, holding a text that
/// overflows it and an icon that name nothing of their own; drawn over a backdrop of stripes, in each state it can be
/// told it is in, under a scrolled pinned header and half way through a collapsing one; and beside it, one of each node
/// of rule 3 it stages.
/// </para>
/// <para>
/// A member whose value the stage leaves null (a gradient, a hover, a run's override) is SEEDED when a path goes
/// below it: the probe's reference is the stage with that value at its seed, and the probe changes one member of the
/// seed. So a gradient's opaque stops never hide the background the background's probe asks about, and the gradient's
/// own members are still asked about over it.
/// </para>
/// </summary>
internal sealed class StyleStage
{
    private static readonly ColorToken Fill = new(Color.FromRgba(0x34, 0x56, 0x9A, 0xC8), Color.FromRgba(0x9A, 0x56, 0x34, 0xC8));
    private static readonly ColorToken Ink = new(Color.FromRgb(0x10, 0x14, 0x18), Color.FromRgb(0xF0, 0xF4, 0xF8));
    private static readonly ColorToken Rule = new(Color.FromRgb(0xC0, 0x30, 0x30), Color.FromRgb(0x30, 0xC0, 0xC0));
    private static readonly ColorToken StripeA = new(Color.FromRgb(0x20, 0x20, 0x20), Color.FromRgb(0xE0, 0xE0, 0xE0));
    private static readonly ColorToken StripeB = new(Color.FromRgb(0xF0, 0xD0, 0x40), Color.FromRgb(0x40, 0x60, 0xF0));
    private static readonly ColorToken Wash = new(Color.FromRgba(0xFF, 0x80, 0x00, 0x90), Color.FromRgba(0x00, 0x80, 0xFF, 0x90));
    private static readonly ColorToken Tide = new(Color.FromRgba(0x00, 0xA0, 0x60, 0x90), Color.FromRgba(0xA0, 0x00, 0x60, 0x90));

    private static readonly IconGlyph Square = new("square", "M4 4h16v16H4z");

    private static readonly VectorDrawing Art = new(0, 0, 20, 20,
    [
        new VectorShape("M0 0 H14 V14 H0 Z", new VectorPaint(VectorPaintKind.Solid, Color.FromRgb(0x80, 0x20, 0xC0))),
        new VectorShape("M6 6 H20 V20 H6 Z", new VectorPaint(VectorPaintKind.Inherit, Color.Black.WithOpacity(0.6f))),
    ]);

    /// <summary>The value a path goes below when the stage leaves it null, by type.</summary>
    private static readonly Dictionary<Type, object> Seeds = new()
    {
        [typeof(SolidBrush)] = Brush.Solid(Wash),
        [typeof(LinearGradient)] = Brush.Linear(GradientDirection.ToBottom,
            Wash, new GradientStop(Rule.WithOpacity(0.5f), 0.4f), Tide),
        [typeof(RadialGradient)] = Brush.Radial(new Point(0.3f, 0.4f), RadialExtent.Dp(60, 40), Wash, Tide),
        [typeof(LayeredBrush)] = Brush.Layered(Fill, Brush.Linear(GradientDirection.ToBottom, Wash, Tide)),
        [typeof(StyleDiff)] = new StyleDiff(),
        // A state's border of the stage's own width, four sides alike: a collapsed look keeps the box's shape, and a
        // member that asks for alike sides takes its sample (#712).
        [typeof(Border)] = new Border(2, Tide),
        // A state's corners, unlike the box's own, and round enough at the top that a header half collapsed, which has
        // scrolled the box's top 32 off, still shows them (#2569).
        [typeof(CornerRadii)] = new CornerRadii(40, 44, 6, 3),
        [typeof(ContentStyle)] = new ContentStyle(),
        [typeof(TypeStyle)] = new TypeStyle(15, 20, FontWeight.Medium, 0.25f, TypeScaling.Linear(1, 1.2f)),
        // Five percent of a window a few hundred dp wide falls between its floor and its ceiling, so each of the three moves it.
        [typeof(FluidSize)] = new FluidSize(4, 5, 20),
        [typeof(TransitionSpec)] = new TransitionSpec(StyleChannels.Colors, 120),
        [typeof(ShadowSpec)] = new ShadowSpec(0, 2, 6, 1, Rule),
        [typeof(Transform2D)] = Transform2D.Translate(0),
        [typeof(Point)] = new Point(0.25f, 0.5f),
        [typeof(GridPattern)] = new GridPattern(12, Rule),
        [typeof(DrawingPattern)] = new DrawingPattern(Art, 17, tint: Rule) { Opacity = 0.7f, Anchor = new Point(0.25f, 0.5f) },
        [typeof(ImagePattern)] = new ImagePattern("img/tile.png", 30, 20) { DarkSource = "img/tile-dark.png", Anchor = new Point(0.25f, 0.5f) },
        [typeof(TextRun)] = new TextRun("a run", Rule) { Weight = FontWeight.Bold },
    };

    /// <summary>The key of the staged box, by which a test finds it in what a realizer laid out.</summary>
    public const string BoxKey = "style-stage";

    private readonly BoxStyle _box;
    private readonly IReadOnlyDictionary<Type, NodeRecipe> _nodes;

    private StyleStage(BoxStyle box, IReadOnlyDictionary<Type, NodeRecipe> nodes)
    {
        _box = box;
        _nodes = nodes;
    }

    /// <summary>The stage.</summary>
    public static StyleStage Default { get; } = new(new BoxStyle
    {
        Width = 160,
        MinWidth = 100,
        MinHeight = 100,
        MaxWidth = 240,
        MaxHeight = 240,
        Padding = new EdgeInsets(8, 6, 10, 4),
        Background = Fill,
        CornerRadius = new CornerRadii(8, 10, 12, 6),
        Border = new Border(2, Rule),
        Elevation = 1,
        Clip = true,
    }, new[]
    {
        NodeRecipe.Of(typeof(Text), "A staged text, long enough to wrap"),
        NodeRecipe.Of(typeof(Icon), Square),
        // Zoomed past its fit, so the picture is cropped on both axes and a focal point moves it on either. A width
        // alone, so the aspect decides the height and a declared one is drawn (#682).
        NodeRecipe.Of(typeof(Image), new ImageSource("https://img.example/photo.png", 64, 40))
            .With("width", (SizeValue)64f).With("zoom", 1.5f),
        NodeRecipe.Of(typeof(Vector), Square, 24f),
        NodeRecipe.Of(typeof(Drawing), Art, SizeValue.Fixed(48)),
        NodeRecipe.Of(typeof(Spinner)),
    }.ToDictionary(recipe => recipe.Type));

    /// <summary>The staged box's style.</summary>
    public BoxStyle Box => _box;

    /// <summary>How the stage builds its node of <paramref name="type"/>.</summary>
    public NodeRecipe Recipe(Type type) => _nodes[type];

    /// <summary>What a path of <paramref name="root"/> changes, alone: the staged box holding its content, or the node.</summary>
    public VisualNode Subject(Type root, StageMedium medium) => root == typeof(BoxStyle) ? Staged(medium) : _nodes[root].Build();

    /// <summary>True when the stage has a node of <paramref name="type"/>: every other node of rule 3 is unprobed.</summary>
    public bool Stages(Type type) => type == typeof(BoxStyle) || _nodes.ContainsKey(type);

    /// <summary>The value the stage gives <paramref name="path"/>'s member, or null where a value above it is null.</summary>
    public object? Get(StylePath path) => Get(path.Root, path.Steps);

    /// <summary>
    /// The reference a probe of <paramref name="path"/> is compared with: the stage, with every null value the path goes
    /// below at its seed, and every list it goes into holding the element it names.
    /// </summary>
    public StyleStage Reference(StylePath path)
    {
        var stage = this;
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var step = path.Steps[i];
            var last = i == path.Steps.Count - 1;
            if (last && !step.Each) break;
            var prefix = path.Steps.Take(i + 1).ToList();
            // For a step into a list, what is held is the LIST: the element the path reaches is looked for in it below.
            var held = stage.Get(path.Root, step.Each ? [.. path.Steps.Take(i), step with { Each = false, Kind = null }] : prefix);
            if (step.Each)
            {
                var items = held is System.Collections.IEnumerable list ? list.Cast<object?>().ToList() : [];
                var kind = step.Reached;
                if (!items.Any(item => item is not null && kind.IsInstanceOfType(item)))
                {
                    var element = StyleSurface.ElementOf(step.Type)!;
                    var grown = Array.CreateInstance(element, items.Count + 1);
                    for (var j = 0; j < items.Count; j++) grown.SetValue(items[j], j);
                    grown.SetValue(SeedOf(kind, path), items.Count);
                    stage = stage.Set(path.Root, prefix, grown, each: false);
                }
            }
            else if (held is null)
                stage = stage.Set(path.Root, prefix, SeedOf(step.Reached, path), each: false);
        }
        // A state's size needs both of the box's sides stated (#2569), so it is asked of a box that states its height too;
        // every other member is asked of one whose height hugs what it holds.
        if (path.Steps.Any(step => step.Owner == typeof(StyleDiff)
                && step.Member is nameof(StyleDiff.Width) or nameof(StyleDiff.Height)))
            return new StyleStage(stage._box with { Height = 150 }, stage._nodes);
        // A state's border lies in the room the box's own keeps, and a box that clips holds its content inside that room,
        // so over the content or under it, it covers nothing (#3422). It is asked of a box its content goes past.
        return path.Last.Owner == typeof(Border) && path.Last.Member == nameof(Border.Overlay)
                && path.Steps.Any(step => step.Owner == typeof(StyleDiff))
            ? new StyleStage(stage._box with { Clip = false }, stage._nodes)
            : stage;
    }

    /// <summary>The stage with <paramref name="path"/>'s member at <paramref name="value"/>.</summary>
    /// <exception cref="ArgumentException">The vocabulary refuses the value there.</exception>
    public StyleStage With(StylePath path, object? value) => Set(path.Root, path.Steps, value, each: true);

    /// <summary>
    /// The stage after a change its transitions glide: the box's colours, opacity, transform, shadow, filter and size,
    /// and the staged text's colour. A path that is a transition is drawn from the stage to this, at a time inside it.
    /// </summary>
    public StyleStage Moved()
    {
        var moved = _box with
        {
            Background = Wash,
            Border = _box.Border.WithColor(Tide),
            Opacity = 0.6f,
            Transform = Transform2D.Translate(12, 4),
            Elevation = 4,
            Blur = 3,
            Width = 200,
        };
        var nodes = _nodes.ToDictionary(pair => pair.Key, pair => pair.Value);
        nodes[typeof(Text)] = nodes[typeof(Text)].With("color", Wash);
        return new StyleStage(moved, nodes);
    }

    /// <summary>
    /// The parts of the scene a path of <paramref name="root"/> draws on: the box in each place the medium holds it,
    /// for a box style; the node alone, for a node. Each part has a name and is drawn on its own.
    /// </summary>
    public IReadOnlyList<(string Name, VisualNode Node)> Parts(Type root, StageMedium medium)
    {
        if (root != typeof(BoxStyle)) return [(root.Name, Placed(_nodes[root].Build()))];
        if (medium == StageMedium.Message) return [("rest", Staged(medium))];
        return
        [
            ("rest", OverStripes(Staged(medium))),
            // In a control that holds text, whose boxes show their Populated diff (#3010).
            ("populated", OverStripes(new Control(Staged(medium), populated: true))),
            ("hovered", OverStripes(new Simulated(SimulatedState.Hovered, Staged(medium)))),
            ("focused", OverStripes(new Simulated(SimulatedState.Focused, new Pressable(Staged(medium), () => { })))),
            ("pressed", OverStripes(new Simulated(SimulatedState.Pressed, new Pressable(Staged(medium), () => { })))),
            ("scrolled", new ScrollView(new Column(gap: 0)
            {
                new Pinned(OverStripes(Staged(medium))),
                new Box(new BoxStyle { Width = 200, Height = 600 }),
            })
            {
                Height = 200,
                Offset = 40,
            }),
            // Half collapsed: a header that collapses by 80, scrolled by 40, publishes 0.5 to the boxes in it (#2426). The
            // box stands 40 down the header, the part the collapse takes above the viewport, so its top edge is seen (#712).
            ("collapsed", new ScrollView(new Column(gap: 0)
            {
                new Pinned(new Column(gap: 0) { new Box(new BoxStyle { Height = 40 }), OverStripes(Staged(medium)) })
                    { CollapseExtent = 80 },
                new Box(new BoxStyle { Width = 200, Height = 600 }),
            })
            {
                Height = 200,
                Offset = 40,
            }),
        ];
    }

    /// <summary>The staged box, holding its content.</summary>
    private Box Staged(StageMedium medium) => new(_box, Content(medium)) { Key = BoxKey };

    /// <summary>
    /// What the box holds, naming nothing of its own: a paragraph that wraps (so a line limit has lines to cut), and on
    /// a screen a line of an icon and a text above it and a bar wider than the box (so a clip has something to hide),
    /// while the box's height hugs what it holds (so its bottom padding shows).
    /// </summary>
    private static VisualNode Content(StageMedium medium)
    {
        var paragraph = new Text("A paragraph that wraps onto lines");
        if (medium == StageMedium.Message) return paragraph;
        return new Column(gap: 2)
        {
            new Row(gap: 4) { new Icon(Square), new Text("A line") },
            new Box(new BoxStyle { Width = 220, Height = 6, Background = StripeB }),
            paragraph,
        };
    }

    /// <summary>The box over a backdrop of stripes, so a blur, an opacity and a translucent fill have something to change.</summary>
    private static VisualNode OverStripes(VisualNode box)
    {
        var stripes = new Row(gap: 0);
        for (var i = 0; i < 12; i++)
            stripes.Add(new Box(new BoxStyle { Width = 20, Height = 200, Background = i % 2 == 0 ? StripeA : StripeB }));
        var stack = new Primitives.Stack();
        stack.Add(stripes);
        stack.Add(new Positioned(box, top: 8, start: 8));
        return stack;
    }

    /// <summary>A node of rule 3 on a plain surface, in a column that lets it take its own size.</summary>
    private static VisualNode Placed(VisualNode node) => new Column(gap: 0) { node };

    private static object SeedOf(Type type, StylePath path)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        return Seeds.TryGetValue(core, out var seed)
            ? seed
            : throw new InvalidOperationException(
                $"{path.Name}: the stage leaves a {core.Name} null and has no seed for it. Add one to StyleStage.Seeds.");
    }

    private object? Get(Type root, IReadOnlyList<StyleStep> steps)
    {
        object? value = root == typeof(BoxStyle) ? _box : null;
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            value = i == 0 && root != typeof(BoxStyle)
                ? _nodes[root].Get(step.Member)
                : value is null ? null : Member(value, step.Member).GetValue(value);
            if (value is null) return null;
            if (step.Each) value = ElementIn((System.Collections.IEnumerable)value, step);
            // A member that holds another kind of its closed set holds nothing a path of this one can reach.
            else if (step.Kind is not null && !step.Kind.IsInstanceOfType(value)) return null;
        }
        return value;
    }

    /// <summary>The stage with the value at <paramref name="steps"/> replaced. With <paramref name="each"/>, a last step
    /// that goes into a list replaces the element; without it, the list itself.</summary>
    private StyleStage Set(Type root, IReadOnlyList<StyleStep> steps, object? value, bool each)
    {
        if (root == typeof(BoxStyle))
        {
            var box = (BoxStyle)SetIn(_box, steps, 0, value, each)!;
            // A value built again (WithMember) may have left the box's border out to take the collapsed look's, which
            // no app can write: that refusal is the collapsed look's (#712).
            Refusing(nameof(BoxStyle.Collapsed), () => { box.RequireCollapsedBorder(); return box; });
            return new StyleStage(box, _nodes);
        }
        var recipe = _nodes[root];
        var first = steps[0];
        var held = recipe.Get(first.Member);
        var nodes = _nodes.ToDictionary(pair => pair.Key, pair => pair.Value);
        var into = Into(held, first, steps, 0, value, each);
        nodes[root] = steps.Count > 1 ? Refusing(first.Member, () => recipe.With(first.Member, into)) : recipe.With(first.Member, into);
        return new StyleStage(_box, nodes);
    }

    private static object? SetIn(object? owner, IReadOnlyList<StyleStep> steps, int index, object? value, bool each)
    {
        if (index == steps.Count) return value;
        var step = steps[index];
        var held = Member(owner!, step.Member).GetValue(owner);
        var into = Into(held, step, steps, index, value, each);
        // Above the member the path asks about, a refusal is the owner's, of a value the member took.
        return index < steps.Count - 1
            ? Refusing(step.Member, () => WithMember(owner!, step.Member, into))
            : WithMember(owner!, step.Member, into);
    }

    /// <summary><paramref name="set"/>, its refusal turned into the refusal of the member <paramref name="owner"/> above.</summary>
    private static T Refusing<T>(string owner, Func<T> set)
    {
        try
        {
            return set();
        }
        catch (ArgumentException refused) when (refused is not OwnerRefusedException)
        {
            throw new OwnerRefusedException(owner, refused);
        }
    }

    /// <summary>The new value of the member <paramref name="step"/> names, which holds <paramref name="held"/>.</summary>
    private static object? Into(object? held, StyleStep step, IReadOnlyList<StyleStep> steps, int index, object? value, bool each)
    {
        var last = index == steps.Count - 1;
        if (!step.Each || (last && !each)) return last ? value : SetIn(held, steps, index + 1, value, each);
        var items = ((System.Collections.IEnumerable)held!).Cast<object?>().ToArray();
        var at = IndexIn(items, step);
        var element = StyleSurface.ElementOf(step.Type)!;
        var replaced = Array.CreateInstance(element, items.Length);
        for (var i = 0; i < items.Length; i++) replaced.SetValue(items[i], i);
        replaced.SetValue(last ? value : SetIn(items[at], steps, index + 1, value, each), at);
        return replaced;
    }

    private static object? ElementIn(System.Collections.IEnumerable list, StyleStep step)
    {
        var items = list.Cast<object?>().ToArray();
        var at = Array.FindIndex(items, item => item is not null && step.Reached.IsInstanceOfType(item));
        return at < 0 ? null : items[at];
    }

    private static int IndexIn(object?[] items, StyleStep step)
    {
        var at = Array.FindIndex(items, item => item is not null && step.Reached.IsInstanceOfType(item));
        return at >= 0 ? at : throw new InvalidOperationException($"No {step.Reached.Name} in the list {step.Member} holds.");
    }

    private static PropertyInfo Member(object owner, string name) =>
        owner.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
        ?? throw new InvalidOperationException($"{owner.GetType().Name} has no member {name}.");

    /// <summary>
    /// <paramref name="owner"/> with the member <paramref name="name"/> at <paramref name="value"/>: a copy with the
    /// member set where it has a setter and the type takes the value beside the others, and otherwise the value built
    /// again (<see cref="Rebuilt"/>).
    /// </summary>
    private static object WithMember(object owner, string name, object? value)
    {
        var property = Member(owner, name);
        try
        {
            if (property.SetMethod is { IsPublic: true })
                try
                {
                    var copy = Copy(owner);
                    property.SetValue(copy, value);
                    return copy;
                }
                catch (TargetInvocationException refused) when (refused.InnerException is ArgumentException)
                {
                    // Refused beside another member (a tile's fit beside a length): built again without it, below.
                }
            return Rebuilt(owner, name, value);
        }
        catch (TargetInvocationException invocation) when (invocation.InnerException is not null)
        {
            throw invocation.InnerException;
        }
    }

    /// <summary>
    /// <paramref name="owner"/> built again through its widest constructor, with <paramref name="name"/> at
    /// <paramref name="value"/> and every other member it holds. Where the type refuses the new value beside them, the
    /// optional constructor arguments are left at their defaults one at a time, in order, until it takes it, and a
    /// settable member it refuses is left out: what setting the member means is what the type allows beside it.
    /// </summary>
    private static object Rebuilt(object owner, string name, object? value)
    {
        var constructor = StyleSurface.WidestConstructor(owner.GetType())!;
        var optional = constructor.GetParameters()
            .Where(parameter => parameter.HasDefaultValue && !string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase))
            .Select(parameter => parameter.Name!)
            .ToList();
        var dropped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var attempt = 0; ; attempt++)
            try
            {
                return Build(owner, constructor, name, value, dropped);
            }
            catch (TargetInvocationException refused) when (refused.InnerException is ArgumentException && attempt < optional.Count)
            {
                dropped.Add(optional[attempt]);
            }
    }

    private static object Build(object owner, ConstructorInfo constructor, string name, object? value, IReadOnlySet<string> dropped)
    {
        var type = owner.GetType();
        var parameters = constructor.GetParameters();
        var arguments = parameters.Select(parameter =>
            string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase) ? value
            : !dropped.Contains(parameter.Name!)
              && type.GetProperty(parameter.Name!, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) is { } held
                ? held.GetValue(owner)
                : NodeRecipe.DefaultOf(parameter)).ToArray();
        var rebuilt = constructor.Invoke(arguments);
        var named = parameters.Select(parameter => parameter.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!named.Contains(name)) Member(rebuilt, name).SetValue(rebuilt, value);
        foreach (var settable in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.SetMethod is { IsPublic: true } && !named.Contains(p.Name) && p.Name != name))
        {
            var was = settable.GetValue(owner);
            if (Equals(was, settable.GetValue(rebuilt))) continue;
            try
            {
                settable.SetValue(rebuilt, was);
            }
            catch (TargetInvocationException refused) when (refused.InnerException is ArgumentException)
            {
                // Refused beside the new value: the rebuilt value goes without it.
            }
        }
        return rebuilt;
    }

    /// <summary>A copy of a value: a boxed struct boxed again, a record cloned.</summary>
    private static object Copy(object value) =>
        value.GetType().IsValueType
            ? RuntimeHelpers.GetObjectValue(value)!
            : value.GetType().GetMethod("<Clone>$")?.Invoke(value, null)
              ?? throw new InvalidOperationException($"{value.GetType().Name} is neither a struct nor a record: it cannot be copied.");
}
