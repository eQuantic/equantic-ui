namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a transition track glides: one number a node lays out or paints with, under its
/// <see cref="Primitives.TransitionSpec"/>. A colour is one channel and four tracks (red, green, blue
/// and alpha, each retargeting on its own, as CSS interpolates a colour); a member of a list is one
/// channel at an index (<see cref="TrackKey"/>).
/// </summary>
public enum GlideChannel
{
    /// <summary>A box's fixed width, or a table mark's, glided in layout.</summary>
    Width,

    /// <summary>A box's fixed height, or a table mark's, glided in layout.</summary>
    Height,

    /// <summary>A <see cref="Primitives.Flexible"/>'s or a <see cref="Primitives.Spacer"/>'s weight.</summary>
    Flex,

    Opacity,

    TranslateX,

    TranslateY,

    Rotation,

    ScaleX,

    ScaleY,

    /// <summary>A shadow of the box's list: its offsets, blur, spread and colour, at twice its position among the shadows
    /// of its kind, plus one for an inner one.</summary>
    ShadowOffsetX,

    ShadowOffsetY,

    ShadowBlur,

    ShadowSpread,

    ShadowColor,

    Background,

    Border,

    /// <summary>Where a table's mark stands in its grid across, glided in layout.</summary>
    Left,

    /// <summary>Where a table's mark stands in its grid down, glided in layout.</summary>
    Top,
}
