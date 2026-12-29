namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a border sits against its box's edge (#712): the word Flutter and Figma give it. Append-only, as every enum of
/// the vocabulary.
/// </summary>
public enum BorderAlign : byte
{
    /// <summary>All of its width inside the edge: the default, and CSS's border.</summary>
    Inside,

    /// <summary>Half of its width on each side of the edge.</summary>
    Center,

    /// <summary>All of its width outside the edge, around the box.</summary>
    Outside,
}
