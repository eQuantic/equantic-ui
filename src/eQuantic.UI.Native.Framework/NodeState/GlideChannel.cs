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

    /// <summary>The elevation's shadow, resolved from the theme: its offset, blur, spread and colour.</summary>
    ElevationOffsetY,

    ElevationBlur,

    ElevationSpread,

    ElevationColor,

    /// <summary>A custom shadow, at its index among the shadows the box draws.</summary>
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

    /// <summary>How far a box blurs what it draws.</summary>
    Blur,

    /// <summary>What a state adds to a box's width, glided in layout (#2569): a track of its own beside
    /// <see cref="Width"/>'s, which glides the width a rebuild changed.</summary>
    StateWidth,

    /// <summary>What a state adds to a box's height, as <see cref="StateWidth"/> is its width's.</summary>
    StateHeight,

    /// <summary>A box's corner radius, at its index: top left, top right, bottom right, bottom left (#2569).</summary>
    Corner,
}
