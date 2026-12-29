using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a <see cref="Measured"/>'s position keeps: the size it last reported.
/// <para>
/// The node is rebuilt every pass, so it remembers nothing itself, and the callback fires for a size that
/// changed and for no other frame. Kept on the position (<see cref="NodeStates"/>), so a
/// <see cref="Measured"/> drawn at the place of another reports its own first size.
/// </para>
/// </summary>
internal sealed class MeasuredState
{
    /// <summary>The size last reported, or null before the first.</summary>
    public Size? Reported;

    /// <summary>
    /// Records the size the frame drew at <paramref name="at"/> and answers whether it is news: the first one, or
    /// one that differs from the last. A node with no position keeps nothing, and so reports nothing.
    /// </summary>
    public static bool Changed(Element? at, Size size)
    {
        if (NodeStates.For<MeasuredState>(at) is not { } state || state.Reported == size) return false;
        state.Reported = size;
        return true;
    }
}
