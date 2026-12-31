namespace eQuantic.UI.Primitives;

/// <summary>Image fit modes (spec A11).</summary>
public enum ImageFit : byte
{
    /// <summary>Letterboxed inside the slot, whole source visible.</summary>
    Contain = 0,
    /// <summary>Center-crop fill (the default for photos).</summary>
    Cover = 1,
    /// <summary>Distorting fill — reserved for art that tolerates it.</summary>
    Stretch = 2,
}
