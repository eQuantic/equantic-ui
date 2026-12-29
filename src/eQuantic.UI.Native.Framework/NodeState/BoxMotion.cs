using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What each channel of one box glides on this frame (#2728, #3012): the motion of the states it is drawn in, the one
/// laid last first, over the motion it rests with. Asked by the track, so every number a box glides belongs to one
/// family, and read through its parts, so a box in a state merges nothing and allocates nothing.
/// </summary>
internal readonly struct BoxMotion
{
    private readonly TransitionSpec? _rest;
    private readonly StyleDiff? _scrolled, _populated, _hover, _focus, _pressed;
    private readonly ActiveStates _active;
    private readonly StyleChannels _followed;

    /// <summary>
    /// The motion of a box that declares <paramref name="declared"/> and is drawn in <paramref name="active"/>.
    /// <paramref name="followed"/> are the channels its collapsed look follows the scroll by, which no motion touches
    /// (#1558).
    /// </summary>
    public BoxMotion(in BoxStyle declared, ActiveStates active = default, StyleChannels followed = StyleChannels.None)
    {
        _rest = declared.Transition;
        _scrolled = declared.Scrolled;
        _populated = declared.Populated;
        _hover = declared.Hover;
        _focus = declared.Focus;
        _pressed = declared.Pressed;
        _active = active;
        _followed = followed;
    }

    /// <summary>Whether anything of the box glides, at rest or into one of its states.</summary>
    public bool Moves => _rest is not null || _scrolled?.Transition is not null || _populated?.Transition is not null
        || _hover?.Transition is not null || _focus?.Transition is not null || _pressed?.Transition is not null;

    /// <summary>
    /// The motion <paramref name="track"/> glides on, or null where nothing of the box names its channel. A channel only
    /// a state the box is not in names answers an entry of no time, so what it holds is remembered and the way into that
    /// state has somewhere to start from.
    /// </summary>
    public TransitionSpec? Of(GlideChannel track)
    {
        var channel = Family(track);
        if ((_followed & channel) != 0) return null;
        return _active.Pressed?.Transition?.MotionOf(channel)
               ?? _active.Focus?.Transition?.MotionOf(channel)
               ?? _active.Hover?.Transition?.MotionOf(channel)
               ?? _active.Populated?.Transition?.MotionOf(channel)
               ?? _active.Scrolled?.Transition?.MotionOf(channel)
               ?? _rest?.MotionOf(channel)
               ?? (Named(channel) ? TransitionSpec.Snap(channel) : null);
    }

    private bool Named(StyleChannels channel) =>
        _scrolled?.Transition?.MotionOf(channel) is not null || _populated?.Transition?.MotionOf(channel) is not null
        || _hover?.Transition?.MotionOf(channel) is not null || _focus?.Transition?.MotionOf(channel) is not null
        || _pressed?.Transition?.MotionOf(channel) is not null;

    private static StyleChannels Family(GlideChannel track) => track switch
    {
        GlideChannel.Background or GlideChannel.Border => StyleChannels.Colors,
        GlideChannel.Opacity => StyleChannels.Opacity,
        GlideChannel.TranslateX or GlideChannel.TranslateY or GlideChannel.Rotation or GlideChannel.ScaleX
            or GlideChannel.ScaleY => StyleChannels.Transform,
        GlideChannel.ShadowOffsetX or GlideChannel.ShadowOffsetY or GlideChannel.ShadowBlur or GlideChannel.ShadowSpread
            or GlideChannel.ShadowColor => StyleChannels.Shadow,
        GlideChannel.Blur => StyleChannels.Filters,
        GlideChannel.Width or GlideChannel.Height or GlideChannel.Flex or GlideChannel.Left or GlideChannel.Top
            or GlideChannel.StateWidth or GlideChannel.StateHeight or GlideChannel.TypeSize
            or GlideChannel.TypeLineHeight or GlideChannel.TypeTracking or GlideChannel.TypeWeight
            or GlideChannel.Cutout => StyleChannels.Size,
        GlideChannel.Corner => StyleChannels.Corners,
        _ => throw new ArgumentOutOfRangeException(nameof(track), track, "A glide channel names its family here."),
    };
}
