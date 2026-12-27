namespace BenchBoard.Harness.Editors;

/// <summary>One frame painted while the wheel turned.</summary>
/// <param name="AtMs">When it was painted, on the page's clock.</param>
/// <param name="Covered">How many of eight points down the middle of the view had a line drawn over them.</param>
/// <param name="Moved">Whether the lines were somewhere else in the frame before.</param>
public sealed record ScrollFrame(double AtMs, int Covered, bool Moved)
{
    /// <summary>The points of the middle of the view each frame looks at.</summary>
    public const int Points = 8;

    public bool IsHole => Covered < Points;
}
