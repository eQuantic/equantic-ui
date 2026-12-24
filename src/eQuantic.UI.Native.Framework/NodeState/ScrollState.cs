namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a <see cref="Primitives.ScrollView"/>'s position keeps: where the host scrolled it, and where
/// a wheel or a fling sent it while it glides there. Moved through the host's
/// <see cref="ScrollClock"/>; read off the position by the layout and the paint walk.
/// </summary>
internal sealed class ScrollState : IDisposable
{
    /// <summary>Where the view stands: the node's own <c>Offset</c> from its first measure (<see cref="Horizontal"/>),
    /// and then where the host scrolled it or the app asked it to go.</summary>
    public float Offset;

    /// <summary>The axis the view was opened on, or null before its first measure, which writes the node's own
    /// <c>Offset</c>: it starts the view and never moves it again (#2641). A view that turns to the other axis is
    /// opened again, since where it stood on one says nothing of the other.</summary>
    public bool? Horizontal;

    /// <summary>Where the view glides to, or null when it does not.</summary>
    public float? Target;

    /// <summary>The version of the last <see cref="Primitives.ScrollRequest"/> the view went to, or null
    /// while it has honoured none: the same request built again moves nothing.</summary>
    public int? Requested;

    /// <summary>Whether the clock holds it among the gliding views, so it is listed once.</summary>
    public bool Listed;

    /// <summary>Whether its position left the tree: a glide in flight ends there, where the path's
    /// would have gone on moving whatever node took the path next.</summary>
    public bool Released;

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Released = true;
}
