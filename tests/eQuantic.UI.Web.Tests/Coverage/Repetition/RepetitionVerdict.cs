namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>What comparing the measured repetition with the baseline found. Empty everywhere is a pass.</summary>
public sealed record RepetitionVerdict(
    IReadOnlyList<string> Unlisted,
    IReadOnlyList<string> Grown,
    IReadOnlyList<string> Shrunk,
    IReadOnlyList<string> Unexplained)
{
    /// <summary>Whether the code repeats nothing the baseline does not already hold.</summary>
    public bool HoldsNothingNew => Unlisted.Count == 0 && Grown.Count == 0;

    public bool IsClean => HoldsNothingNew && Shrunk.Count == 0 && Unexplained.Count == 0;
}
