namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a field's label sits (#815), by Compose's three names (<c>TextFieldLabelPosition</c>). A theme's language states
/// it in <see cref="InputTheme.LabelPlacement"/>, and an instance says another through its style. Append-only, as every
/// enum of the vocabulary.
/// </summary>
public enum LabelPlacement : byte
{
    /// <summary>Over the container, where it stays.</summary>
    Above = 0,

    /// <summary>Inside the container: at rest where the text will be, raised to its top while the field is focused or
    /// holds text.</summary>
    Inside = 1,

    /// <summary>At rest inside, raised onto the container's top edge, whose border makes way for it
    /// (<see cref="Border.Cutout"/>).</summary>
    Cutout = 2,
}
