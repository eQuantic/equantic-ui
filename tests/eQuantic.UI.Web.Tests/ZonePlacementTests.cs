using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Where a carried block lands in a zone, where a key moves it, and which zone a key takes it to (#2117): the
/// arithmetic both targets run (<see cref="ZonePlacement"/>). The browser runs its transpiled twin, tested with the
/// same figures in <c>drop-zone.spec.ts</c>, and the Photon host runs this.
/// </summary>
public class ZonePlacementTests
{
    [Theory]
    // A day 480 tall, a block 48 tall, a step of 24 (half an hour).
    [InlineData(98, 96)]
    [InlineData(110, 120)]
    [InlineData(-30, 0)]
    [InlineData(479, 432)]
    // A half rounds as .NET rounds, to the even step: 2.5 steps is 2, 3.5 is 4.
    [InlineData(60, 48)]
    [InlineData(84, 96)]
    public void APlace_IsSnappedToTheNearestStep_AndKeptInsideTheZone(float at, float expected) =>
        ZonePlacement.Snap(at, 480, 48, 24).Should().Be(expected);

    [Fact]
    public void TheFarEdge_IsTheLastStepAtWhichTheBlockStillFits_AndAWholePixelWithoutAStep()
    {
        ZonePlacement.Furthest(470, 48, 24).Should().Be(408, "422 of room holds 17 whole steps of 24");
        ZonePlacement.Snap(900, 470, 48, 24).Should().Be(408);
        ZonePlacement.Furthest(10, 48, 24).Should().Be(0, "a block taller than its zone stands at its top");
        ZonePlacement.Snap(40.4f, 300, 100, 0).Should().Be(40, "an axis without a step takes whole pixels");
    }

    [Fact]
    public void APlace_IsSnappedOnEachAxis()
    {
        var at = ZonePlacement.Place(140, 98, new Size(100, 48), new Size(300, 480), new Size(100, 24));

        at.Should().Be(new Point(100, 96));
    }

    /// <summary>What tells one place of a pointer's carry from the next (#2832) goes on past the zone's edge, where the
    /// place itself is held.</summary>
    [Theory]
    [InlineData(100, 24, 470, 100, 480)]  // held at 432, and the next half hour past it is another place
    [InlineData(100, 24, -40, 100, -48)]  // above the zone's top too
    [InlineData(100, 24, 98, 100, 96)]    // inside, it is the place
    [InlineData(0, 24, 470, 0, 480)]      // an item that fills the axis with no step has one place across it
    [InlineData(0, 0, 470.4f, 140, 470)]  // and goes on by the pixel, on both, in a zone with none
    public void ACarriedCorner_GoesOnPastTheEdge_WhereThePlaceIsHeld(float across, float down, float top, float x, float y) =>
        ZonePlacement.Carried(140, top, new Size(300, 48), new Size(300, 480), new Size(across, down))
            .Should().Be(new Point(x, y));

    /// <summary>A narrow item in a zone stepped on one axis alone goes on by the pixel along the other, inside the zone and
    /// past its edge: a zone of several days reads which one the pointer is over.</summary>
    [Theory]
    [InlineData(0, 24, 140.4f, 98, 140, 96)]
    [InlineData(0, 24, 280.4f, 98, 280, 96)]
    [InlineData(24, 0, 98, 470.4f, 96, 470)]
    public void ACarriedCorner_GoesOnAlongTheAxisWithNoStep_WhereTheItemHasRoom(
        float across, float down, float left, float top, float x, float y) =>
        ZonePlacement.Carried(left, top, new Size(100, 48), new Size(300, 480), new Size(across, down))
            .Should().Be(new Point(x, y));

    [Theory]
    [InlineData(48, 1, 72f)]
    [InlineData(48, -1, 24f)]
    [InlineData(50, 1, 72f)]      // a start between two steps moves to the next one
    [InlineData(0, -1, null)]     // the zone's top: the cue to go to the zone above
    [InlineData(432, 1, null)]    // the last step that fits: the cue to go to the zone below
    public void AKey_MovesOneStep_AndAnswersNullPastTheEdge(float at, int direction, float? expected) =>
        ZonePlacement.KeyStep(at, direction, 480, 48, 24).Should().Be(expected);

    [Fact]
    public void AKeyOnAnAxisWithoutAStep_AnswersNull_SoTheZonesAreTheSteps() =>
        ZonePlacement.KeyStep(10, 1, 480, 48, 0).Should().BeNull();

    [Fact]
    public void AKeyTakesABlockToTheNearestZoneThatWay_PreferringOneInLine()
    {
        Rect[] days = [new(0, 0, 100, 480), new(100, 0, 100, 480), new(200, 0, 100, 480)];

        ZonePlacement.Neighbour(days, 0, 1, 0).Should().Be(1);
        ZonePlacement.Neighbour(days, 1, -1, 0).Should().Be(0);
        ZonePlacement.Neighbour(days, 2, 1, 0).Should().Be(-1, "no day lies after the last");
        ZonePlacement.Neighbour(days, 0, 0, 1).Should().Be(-1, "no day lies below");

        Rect[] weeks = [.. days, new(0, 500, 100, 480)];
        ZonePlacement.Neighbour(weeks, 0, 1, 0).Should().Be(1, "the next day of the same week comes before the next week");
        ZonePlacement.Neighbour(weeks, 0, 0, 1).Should().Be(3);
    }
}
