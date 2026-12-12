namespace BenchBoard.Harness.Reporting.Published;

/// <summary>What frames a framework's figures: its published artifact, its lines of code, its clean build, offline, and the rounds behind it.</summary>
/// <param name="Framework">The framework's id.</param>
/// <param name="PublishedBytes">The published artifact, every file of the folder.</param>
/// <param name="CodeLines">The app's own lines of code, counted by <c>cloc</c>.</param>
/// <param name="CleanBuildSeconds">The clean build of the published artifact.</param>
/// <param name="WorksOffline">Whether a gesture still works after the connection is lost.</param>
/// <param name="CountedRounds">The rounds counted, the warm-up and the failed ones left out.</param>
/// <param name="FailedRounds">The rounds that failed.</param>
/// <param name="FailedLoads">The loads of the counted rounds that failed.</param>
public sealed record ContextRow(
    string Framework,
    Figure PublishedBytes,
    Figure CodeLines,
    Figure CleanBuildSeconds,
    Verdict WorksOffline,
    Figure CountedRounds,
    Figure FailedRounds,
    Figure FailedLoads);
