namespace eQuantic.UI.Primitives;

/// <summary>How far a progress bar's track runs beside its indicator (<see cref="ProgressTheme.TrackExtent"/>): an
/// anatomy a design language chooses. An ABI like every vocabulary enum (<c>EnumValueAbiTests</c>): a member is appended,
/// never inserted or renumbered.</summary>
public enum ProgressTrack : byte
{
    /// <summary>The whole bar, the indicator drawn over it.</summary>
    Whole = 0,

    /// <summary>Only past the indicator, <see cref="ProgressTheme.TrackGap"/> from it.</summary>
    Remaining = 1,
}
