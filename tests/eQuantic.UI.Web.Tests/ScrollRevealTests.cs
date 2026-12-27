using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// How far a view scrolls to bring a node into view (#676), which both realizers ask. The room is the window from 100 to
/// 500 in every case, and a distance is toward the content's end when positive.
/// </summary>
public class ScrollRevealTests
{
    [Theory]
    // Whole in the room: nothing, at its edges too.
    [InlineData(200, 300, 0)]
    [InlineData(100, 500, 0)]
    // Cut at an edge, or past it: to that edge.
    [InlineData(450, 550, 50)]
    [InlineData(900, 1000, 500)]
    [InlineData(50, 150, -50)]
    [InlineData(-300, -200, -400)]
    // Larger than the room: only while part of the room is left without it.
    [InlineData(50, 700, 0)]
    [InlineData(200, 900, 100)]
    [InlineData(-600, 300, -200)]
    public void Nearest_MovesTheLeastThatShowsIt(float start, float end, float distance) =>
        ScrollReveal.Distance(start, end, 100, 500, ScrollAlignment.Nearest).Should().Be(distance);

    [Theory]
    [InlineData(ScrollAlignment.Start, 100)]
    [InlineData(ScrollAlignment.Center, -50)]
    [InlineData(ScrollAlignment.End, -200)]
    public void ANamedPlace_IsReachedFromAnywhere(ScrollAlignment alignment, float distance) =>
        ScrollReveal.Distance(200, 300, 100, 500, alignment).Should().Be(distance);

    [Theory]
    [InlineData(ScrollAlignment.Start, 0)]
    [InlineData(ScrollAlignment.End, 200)]
    public void ANodeLargerThanTheRoom_ShowsTheEndItWasAskedAt(ScrollAlignment alignment, float distance) =>
        ScrollReveal.Distance(100, 700, 100, 500, alignment).Should().Be(distance);
}
