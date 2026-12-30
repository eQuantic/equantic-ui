namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="Hero"/> on one side of a commit (#1561), as the realizer hands it to <see cref="HeroFlights"/>: one that
/// left the tree, with the box it was last drawn at, or one that arrived in it, with the box it was laid out at.
/// </summary>
[TwinIsTranspiled]
public sealed class HeroSide
{
    /// <param name="node">The Hero.</param>
    /// <param name="position">What the realizer knows the Hero's position by, compared by reference.</param>
    /// <param name="box">The Hero's box, in the window. Empty for one the page does not show.</param>
    /// <param name="motion">The motion a flight to it takes: the Hero's own, or the <see cref="MotionRoles.Flight"/> of
    /// the theme where it stands.</param>
    /// <param name="within">The positions of the Heroes it is inside, or null for none.</param>
    public HeroSide(Hero node, object position, Rect box, MotionSpec motion, IReadOnlyList<object>? within = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(position);
        Node = node;
        Position = position;
        Box = box;
        Motion = motion;
        Within = within ?? [];
    }

    /// <summary>The Hero.</summary>
    public Hero Node { get; }

    /// <summary>What the realizer knows the Hero's position by.</summary>
    public object Position { get; }

    /// <summary>The Hero's box, in the window.</summary>
    public Rect Box { get; }

    /// <summary>The motion a flight to it takes.</summary>
    public MotionSpec Motion { get; }

    /// <summary>The positions of the Heroes it is inside.</summary>
    public IReadOnlyList<object> Within { get; }
}
