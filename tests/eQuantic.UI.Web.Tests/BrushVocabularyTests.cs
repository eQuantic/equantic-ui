using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>The brush as a value (#2528): what it paints with, how its stops resolve and how it fades.</summary>
public class BrushVocabularyTests
{
    private static readonly ColorToken Red = new(Color.FromRgb(0xC0, 0x20, 0x20));
    private static readonly ColorToken Blue = new(Color.FromRgb(0x20, 0x20, 0xC0));
    private static readonly ColorToken White = new(Color.White);
    private static readonly VectorDrawing Art = new(0, 0, 10, 10,
        [new VectorShape("M0 0H10V10H0Z", VectorPaint.Inherit)]);

    [Fact]
    public void AColour_IsASolidOverTheWholeBox_AndNoColourIsNoBrush()
    {
        Brush brush = Red;
        brush.Should().Be(new SolidBrush(Red));
        (brush.Area, brush.ClipTo).Should().Be((BoxArea.Border, BoxArea.Border));
        ColorToken? nothing = null;
        Brush? none = nothing;
        none.Should().BeNull();
    }

    [Fact]
    public void AStopWithNoOffset_TakesTheOneCssGivesIt()
    {
        var gradient = Brush.Linear(GradientDirection.ToRight,
            Red, Blue, new GradientStop(White, 0.8f), new GradientStop(Red, 0.2f), Blue, White);

        gradient.Stops.Select(stop => stop.Offset).Should().Equal(null, null, 0.8f, 0.2f, null, null);
        var resolved = gradient.Resolved.Select(stop => stop.Offset!.Value).ToList();
        resolved.Should().HaveCount(6);
        // The ends stand at 0 and 1, the run between two placed stops is spaced evenly, and a stop below an earlier
        // one moves up to it.
        float[] expected = [0, 0.4f, 0.8f, 0.8f, 0.9f, 1];
        for (var i = 0; i < expected.Length; i++) resolved[i].Should().BeApproximately(expected[i], 1e-6f, $"stop {i}");
    }

    [Fact]
    public void AGradientWithNoStop_OrAnOffsetThatIsNoNumber_IsRefused_NamingTheStops()
    {
        var empty = () => Brush.Linear(GradientDirection.ToRight);
        var infinite = () => Brush.Radial(new GradientStop(Red, float.PositiveInfinity));
        empty.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("stops");
        infinite.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("stops");
    }

    [Fact]
    public void ARadialGradientThatSaysNothing_ReachesTheFarthestCornerFromTheMiddle()
    {
        var radial = Brush.Radial(Red, Blue);
        radial.Center.Should().Be(new Point(0.5f, 0.5f));
        radial.Extent.Should().Be(RadialExtent.FarthestCorner);
    }

    [Fact]
    public void LayersGivenAsALayer_AreTakenApart_AndAnAreaOfTheWholeIsSetOnEach()
    {
        var grid = new GridPattern(8, Blue);
        var layered = Brush.Layered(Red, Brush.Layered(grid, White));

        layered.Layers.Should().Equal(new SolidBrush(Red), grid, new SolidBrush(White));
        var clipped = layered with { ClipTo = BoxArea.Padding };
        clipped.Layers.Select(layer => layer.ClipTo).Should().AllBeEquivalentTo(BoxArea.Padding);
        clipped.Layers.Select(layer => layer.Area).Should().Equal(BoxArea.Border, BoxArea.Padding, BoxArea.Border);
        layered.Layers[0].ClipTo.Should().Be(BoxArea.Border, "the brush it was made from keeps its own");

        var none = () => Brush.Layered();
        none.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("layers");
    }

    [Fact]
    public void TwoBrushesOfTheSameParts_AreEqual()
    {
        Brush one = Brush.Layered(Red, Brush.Linear(GradientDirection.ToBottom, Red, Blue));
        Brush other = Brush.Layered(Red, Brush.Linear(GradientDirection.ToBottom, Red, Blue));
        one.Should().Be(other);
        one.GetHashCode().Should().Be(other.GetHashCode());
        one.Should().NotBe(Brush.Layered(Red, Brush.Linear(GradientDirection.ToBottom, Red, White)));
    }

    [Fact]
    public void ABrushAtHalfOpacity_FadesEveryColour_AndATileByItsOwnOpacity()
    {
        var linen = new ImagePattern("img/linen.png", 120);
        var drawing = new DrawingPattern(Art, 40, tint: White) { Opacity = 0.8f };
        var faded = (LayeredBrush)Brush.Layered(Red, Brush.Linear(GradientDirection.ToRight, Blue, White), linen, drawing)
            .WithOpacity(0.5f);

        faded.Colors.Should().Equal(Red.WithOpacity(0.5f), Blue.WithOpacity(0.5f), White.WithOpacity(0.5f), White);
        faded.Layers[2].Should().Be(linen, "a raster tile states no colour");
        ((DrawingPattern)faded.Layers[3]).Opacity.Should().BeApproximately(0.4f, 1e-6f,
            "a tile fades as a whole, and its tint is not faded a second time");
    }

    /// <summary>What the part look's roles and a brush's opacity are built on: a kind that holds a colour it does not
    /// state would keep it under every theme and at every opacity.</summary>
    [Fact]
    public void EveryKind_StatesEveryColourItHolds_AndRepaintedInItsOwnIsItself()
    {
        Brush[] samples =
        [
            new SolidBrush(Red), Brush.Linear(GradientDirection.ToRight, Red, Blue), Brush.Radial(Red, Blue),
            new GridPattern(8, Red), new DrawingPattern(Art, 40, tint: Red), new ImagePattern("img/linen.png", 120),
            Brush.Layered(Red, Brush.Linear(GradientDirection.ToRight, Blue, White)),
        ];
        samples.Select(sample => sample.GetType()).Should().BeEquivalentTo(
            typeof(Brush).Assembly.GetTypes().Where(type => !type.IsAbstract && typeof(Brush).IsAssignableFrom(type)),
            "a new kind gets a sample here");

        foreach (var sample in samples)
        {
            sample.WithColors(sample.Colors).Should().Be(sample);
            var held = sample.GetType().GetProperties()
                .Where(property => property.PropertyType == typeof(ColorToken) || property.PropertyType == typeof(ColorToken?))
                .Select(property => property.GetValue(sample)).OfType<ColorToken>();
            foreach (var colour in held) sample.Colors.Should().Contain(colour, $"{sample.GetType().Name} holds it");
        }
    }

    [Fact]
    public void ABrushRepainted_TakesTheColoursInTheOrderItStatesThem_AndOneForEach()
    {
        var layered = Brush.Layered(Red, new GridPattern(8, Blue), new ImagePattern("img/linen.png", 120),
            Brush.Linear(GradientDirection.ToRight, Red, Blue));
        layered.Colors.Should().Equal(Red, Blue, Red, Blue);

        var repainted = (LayeredBrush)layered.WithColors([White, White, Blue, Red]);
        repainted.Colors.Should().Equal(White, White, Blue, Red);
        repainted.Layers.Select(layer => layer.BrushKind).Should().Equal(layered.Layers.Select(layer => layer.BrushKind));

        var short_ = () => layered.WithColors([White]);
        short_.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("colors");
    }
}
