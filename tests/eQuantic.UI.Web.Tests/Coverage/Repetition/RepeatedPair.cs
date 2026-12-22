namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// Two files (or one, repeating itself) and the windows they share. <see cref="Windows"/> counts the
/// DISTINCT windows: one that is written three times in <see cref="FileA"/> and once in
/// <see cref="FileB"/> is one.
/// </summary>
public sealed record RepeatedPair(string FileA, string FileB, int Windows, IReadOnlyList<RepeatedBlock> Blocks);
