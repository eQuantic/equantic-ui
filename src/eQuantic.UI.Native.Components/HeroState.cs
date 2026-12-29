using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a <see cref="Hero"/>'s position keeps (#1561): where the last frame drew it and how, which is what a flight
/// starts from once the position leaves the tree.
/// </summary>
internal sealed class HeroState : IDisposable
{
    /// <summary>The flights of the host that draws it, once a frame drew it.</summary>
    public HeroClock? Clock { get; set; }

    /// <summary>The Hero, as the last build wrote it.</summary>
    public Hero Node { get; set; } = null!;

    /// <summary>The position, which a side of a commit is known by.</summary>
    public Element Position { get; set; } = null!;

    /// <summary>What the last frame drew it with. The tree of that frame is alive until the next one ends, so the picture
    /// of a Hero that has just left can still be taken from it.</summary>
    public EmitState Drawn { get; set; }

    /// <summary>The states its place lent it as that frame drew it: <see cref="Drawn"/>'s scope has walked on since.</summary>
    public PlaceLook Look { get; set; }

    /// <summary>The Hero's box in the window, as the last frame drew it.</summary>
    public Rect Box { get; set; }

    /// <summary>Where the last frame's commands for it begin, and how many the frame held after them.</summary>
    public DrawingPlace Place { get; set; }

    /// <inheritdoc cref="Place"/>
    public int End { get; set; }

    /// <summary>Which frame drew it last.</summary>
    public int Frame { get; set; }

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Clock?.Left(this);
}
