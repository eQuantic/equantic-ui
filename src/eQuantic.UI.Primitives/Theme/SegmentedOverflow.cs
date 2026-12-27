namespace eQuantic.UI.Primitives;

/// <summary>
/// What a segmented control does with a label that does not fit its share of the line (#814), a value of
/// <see cref="SegmentedTheme.Overflow"/>. Each is a design language's rule, so it is the theme's to state.
/// </summary>
public enum SegmentedOverflow
{
    /// <summary>One line of segments, each label on one line and cut with an ellipsis where it does not fit: Ant
    /// Design's and Carbon's rule, and the default.</summary>
    Truncate,

    /// <summary>Every label whole, on one line: the segments flow onto as many lines as they need inside the same track,
    /// <see cref="SegmentedTheme.RunGap"/> apart, and the track grows by lines.</summary>
    Wrap,

    /// <summary>One line of segments, each label broken onto as many lines as it needs inside its segment: that segment
    /// grows, and the others keep their height, centred. Compose's segmented button.</summary>
    BreakLabel,
}
