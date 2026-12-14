namespace BenchBoard.Harness.Results;

/// <summary>Context for one framework that is not a timing: the published size, the lines of code and the clean build.</summary>
/// <param name="Framework">The framework's id.</param>
/// <param name="PublishedBytes">The size of the published artifact, every file of the folder.</param>
/// <param name="CodeLines">The lines of code of the app's own source, counted by <c>cloc</c>, or null when it was not installed.</param>
/// <param name="BuildSeconds">The clean build of the published artifact, or null when the run was not asked to build.</param>
public sealed record AppFacts(string Framework, long PublishedBytes, int? CodeLines, double? BuildSeconds);
