namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// One run of repeated windows, read as a block: the lines of code <paramref name="FirstLineA"/> to
/// <paramref name="LastLineA"/> of the first file are the lines <paramref name="FirstLineB"/> to
/// <paramref name="LastLineB"/> of the second, comments and blank lines between them left out.
/// </summary>
public sealed record RepeatedBlock(
    string FileA, int FirstLineA, int LastLineA,
    string FileB, int FirstLineB, int LastLineB)
{
    public override string ToString() => $"{FileA}:{FirstLineA}-{LastLineA} is {FileB}:{FirstLineB}-{LastLineB}";
}
