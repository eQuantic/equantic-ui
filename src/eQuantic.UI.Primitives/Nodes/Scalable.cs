namespace eQuantic.UI.Primitives;

/// <summary>
/// Two or more fingers over any child carry, scale and turn it (#1663), on a screen or on a trackpad: a map, a picture, a
/// board, a 3D view. The node moves nothing itself: each callback hears what the gesture did since its start
/// (<see cref="ScaleReading"/>), and the app draws its content where that puts it.
/// <list type="bullet">
/// <item>One finger is not its own: it presses what it is on, and scrolls the list around it.</item>
/// <item>On a trackpad a pinch and a turn are its own, and so is a swipe where there is no scroll view to scroll.</item>
/// <item>It zooms without fingers too. It is a stop of the keyboard's, where plus zooms in and minus zooms out, and a screen
/// reader offers a zoom of its own. Each step is heard as a whole gesture about the middle, so the app writes nothing for
/// it.</item>
/// </list>
/// It is a <see cref="RawGestureDetector"/> of a <see cref="ScaleGestureRecognizer"/> with a stop around it: an app that wants
/// the gesture beside others of its own hosts the recognizer itself. Layout-transparent: the child owns every visual.
/// </summary>
public sealed class Scalable : SingleChildNode
{
    public override string NodeKind => "scalable";

    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2149).</summary>
    public Scalable(VisualNode child, Action<ScaleReading>? onUpdate = null, Action<ScaleReading>? onStart = null,
        Action<ScaleReading>? onEnd = null, string label = "", ZoomActions? actions = null)
        : base(Detector(child, onUpdate, onStart, onEnd))
    {
        OnUpdate = onUpdate;
        OnStart = onStart;
        OnEnd = onEnd;
        Label = label;
        Actions = actions;
    }

    /// <summary>The fingers moved: what they did since the start.</summary>
    public Action<ScaleReading>? OnUpdate { get; }

    /// <summary>The gesture began: the moment to keep where the content was.</summary>
    public Action<ScaleReading>? OnStart { get; }

    /// <summary>Fewer than two fingers are left. It hears the whole gesture.</summary>
    public Action<ScaleReading>? OnEnd { get; }

    /// <summary>What a screen reader calls it, as <see cref="Group.Label"/> is.</summary>
    public string Label { get; }

    /// <summary>What a reader calls the two steps where the platform asks for a name, or null: they are not offered there,
    /// since no realizer has words of its own to fall back on.</summary>
    public ZoomActions? Actions { get; }

    /// <summary>The gesture's own detector, heard anywhere in the box: two fingers may land between two things a map
    /// draws.</summary>
    private static RawGestureDetector Detector(VisualNode child, Action<ScaleReading>? onUpdate,
        Action<ScaleReading>? onStart, Action<ScaleReading>? onEnd) =>
        new(child,
        [
            new GestureRecognizerFactoryWithHandlers<ScaleGestureRecognizer>(() => new ScaleGestureRecognizer(), scale =>
            {
                scale.OnStart = onStart;
                scale.OnUpdate = onUpdate;
                scale.OnEnd = onEnd;
            }),
        ])
        { Behavior = HitTestBehavior.Translucent };

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
