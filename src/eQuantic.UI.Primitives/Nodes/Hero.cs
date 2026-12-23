namespace eQuantic.UI.Primitives;

/// <summary>
/// A child that flies between two places (#1561): Flutter's <c>Hero</c>. When one screen gives way to another and both
/// show a Hero with the same <see cref="Tag"/>, the picture flies from the box it left to the box it arrives at, above
/// everything else on the screen.
/// <para>
/// The two need not know each other. A page navigation in the browser, or a build that shows another screen on either
/// target, takes one away and brings the other in one step, and that is all a flight needs. A tag on one side alone does
/// not fly, and a tag names one Hero on a screen.
/// </para>
/// <para>
/// It draws its child and adds no box of its own. While a flight to it lasts, its child keeps its place, its semantics
/// and its input, and is drawn by the flight alone.
/// </para>
/// <para>
/// A Hero flies when it leaves one position and arrives at another. One that stays at the SAME position, the same nodes
/// at the same places all the way up, is the same Hero, and does not fly wherever its box goes: a <c>key</c> on either
/// one, or on the screen around it, tells them apart.
/// </para>
/// <para>
/// With Reduce Motion on nothing flies: the arriving Hero fades in at its own place, and neither builder is asked.
/// </para>
/// </summary>
public sealed class Hero : SingleChildNode
{
    /// <param name="tag">What the two Heroes share: the app's own name for what is shown, as <c>$"photo-{item.Id}"</c>.</param>
    /// <param name="child">What is shown.</param>
    /// <param name="motion">The duration and the curve of a flight to this Hero, or null for the
    /// <see cref="MotionRoles.Flight"/> of the theme where it stands.</param>
    /// <param name="path">The path of a flight to this Hero, or null for <see cref="FlightPath.Straight"/>.</param>
    /// <param name="shuttle">What flies, for each frame of a flight to this Hero, or from it when the one it flies to has
    /// none. Null flies the arriving Hero's picture.</param>
    /// <param name="placeholder">What is drawn at this Hero's place while a flight to it lasts, over its child, which
    /// stays there and draws nothing. Null leaves the room empty.</param>
    public Hero(string tag, VisualNode child, MotionSpec? motion = null, FlightPath? path = null,
        Func<HeroShuttle, VisualNode>? shuttle = null, Func<HeroPlaceholder, VisualNode>? placeholder = null)
        : base(child)
    {
        ArgumentException.ThrowIfNullOrEmpty(tag);
        ArgumentNullException.ThrowIfNull(child);
        Tag = tag;
        Motion = motion;
        Path = path;
        Shuttle = shuttle;
        Placeholder = placeholder;
    }

    public sealed override string NodeKind => "hero";

    /// <summary>What this Hero shares with the one it flies to or from.</summary>
    public string Tag { get; }

    /// <summary>The duration and the curve of a flight to this Hero, or null for the theme's.</summary>
    public MotionSpec? Motion { get; }

    /// <summary>The path of a flight to this Hero, or null for a straight one.</summary>
    public FlightPath? Path { get; }

    /// <summary>What flies, or null for the arriving Hero's picture.</summary>
    public Func<HeroShuttle, VisualNode>? Shuttle { get; }

    /// <summary>What is drawn here while a flight to this Hero lasts, or null for its empty room.</summary>
    public Func<HeroPlaceholder, VisualNode>? Placeholder { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
