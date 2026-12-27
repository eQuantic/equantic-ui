namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a transition track glides: one number a node lays out or paints with, under its
/// <see cref="Primitives.TransitionSpec"/>. A colour is one channel and four tracks (red, green, blue
/// and alpha, each interpolated on its own, as CSS interpolates a colour, and all sent to their targets together); a member of a list is one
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

    /// <summary>How far a box blurs what it draws.</summary>
    Blur,

    /// <summary>What a state adds to a box's width, glided in layout (#2569): a track of its own beside
    /// <see cref="Width"/>'s, which glides the width a rebuild changed.</summary>
    StateWidth,

    /// <summary>What a state adds to a box's height, as <see cref="StateWidth"/> is its width's.</summary>
    StateHeight,

    /// <summary>A box's corner radius, at its index: top left, top right, bottom right, bottom left (#2569).</summary>
    Corner,

    /// <summary>The type a box hands down, gliding between its states' (#3010): the size, the line box, the tracking and
    /// the weight, each on a track of its own.</summary>
    TypeSize,

    TypeLineHeight,

    TypeTracking,

    TypeWeight,

    /// <summary>How far a box's border has opened the gap its <see cref="Primitives.BorderCutout"/> takes (#3011).</summary>
    Cutout,
}
