using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// How a type style grows with the person's text size (#343): the three forms of <see cref="TypeScaling"/>, the one
/// resolution every target sets type by, and what each refuses. Every number was measured on .NET (a single, written
/// with the digits it prints), because the twin in the browser has to answer the same one, and the web's
/// <c>calc()</c> and <c>clamp()</c> are held against these by the goldens' browser.
/// </summary>
public class TypeScalingTests
{
    private static readonly Dictionary<string, TypeStyle> Roles = new()
    {
        ["Display"] = new(34, 40, FontWeight.ExtraBold, -0.4f, TypeScaling.Linear(0.3f, 1.15f)),
        ["Heading"] = new(28, 34, FontWeight.Bold, -0.3f, TypeScaling.Linear(0.5f, 1.4f)),
        ["Title"] = new(20, 26, FontWeight.SemiBold, -0.2f, TypeScaling.Linear(0.8f, 1.6f)),
        ["BodyL"] = new(17, 24, FontWeight.Regular, 0, TypeScaling.Linear(1, 2)),
        ["BodyM"] = new(15, 20, FontWeight.Regular, 0, TypeScaling.Linear(1, 2)),
        ["Label"] = new(13, 16, FontWeight.SemiBold, 0.1f, TypeScaling.Linear(1, 2)),
        ["Caption"] = new(12, 16, FontWeight.Medium, 0.2f, TypeScaling.Linear(1, 2)),
        ["TitleSmall"] = new(15, 20, FontWeight.Bold, -0.1f, TypeScaling.Linear(0.8f, 1.6f)),
        ["LabelSmall"] = new(11, 15, FontWeight.Medium, 0.1f, TypeScaling.Linear(1, 2)),
        ["Overline"] = new(10, 14, FontWeight.ExtraBold, 1, TypeScaling.Linear(0.6f, 1.4f)),
    };

    /// <summary>The twelve text sizes of Apple's scale, as factors: the Body size at each over its 17 at the default,
    /// each computed in single precision as the iOS shell reports it.</summary>
    private static readonly float[] AppleFactors = [14f / 17, 15f / 17, 16f / 17, 1f, 19f / 17, 21f / 17, 23f / 17, 28f / 17, 33f / 17, 40f / 17, 47f / 17, 53f / 17];

    private static TypeStyle Apple(float size, float lineHeight, float[] sizes, float[] lines) =>
        new(size, lineHeight, FontWeight.Regular, 0,
            TypeScaling.Stops(AppleFactors.Select((factor, i) => new TypeStop(factor, sizes[i], lines[i])).ToArray()));

    private static readonly TypeStyle Body = Apple(17, 22,
        [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53], [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62]);

    private static readonly TypeStyle LargeTitle = Apple(34, 41,
        [31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60], [38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70]);

    private static readonly TypeStyle Caption2 = Apple(11, 13,
        [11, 11, 11, 11, 13, 15, 17, 20, 24, 29, 34, 40], [13, 13, 13, 13, 18, 20, 22, 25, 30, 35, 41, 48]);

    private static TypeScale Factor(float factor) => TypeScale.Proportional(factor);

    // ---- The handoff's roles -----------------------------------------------------------------------------

    [Theory]
    [InlineData("Display", 1f, 34f, 40f)]
    [InlineData("Display", 1.3f, 37.06f, 43.600002f)]
    [InlineData("Display", 2f, 39.1f, 46f)]
    [InlineData("Display", 3f, 39.1f, 46f)]
    [InlineData("Heading", 1f, 28f, 34f)]
    [InlineData("Heading", 1.3f, 32.2f, 39.1f)]
    [InlineData("Heading", 2f, 39.2f, 47.6f)]
    [InlineData("Heading", 3f, 39.2f, 47.6f)]
    [InlineData("Title", 1f, 20f, 26f)]
    [InlineData("Title", 1.3f, 24.8f, 32.24f)]
    [InlineData("Title", 2f, 32f, 41.600002f)]
    [InlineData("Title", 3f, 32f, 41.600002f)]
    [InlineData("BodyL", 1f, 17f, 24f)]
    [InlineData("BodyL", 1.3f, 22.099998f, 31.199999f)]
    [InlineData("BodyL", 2f, 34f, 48f)]
    [InlineData("BodyL", 3f, 34f, 48f)]
    [InlineData("BodyM", 1f, 15f, 20f)]
    [InlineData("BodyM", 1.3f, 19.5f, 26f)]
    [InlineData("BodyM", 2f, 30f, 40f)]
    [InlineData("BodyM", 3f, 30f, 40f)]
    [InlineData("Label", 1f, 13f, 16f)]
    [InlineData("Label", 1.3f, 16.9f, 20.8f)]
    [InlineData("Label", 2f, 26f, 32f)]
    [InlineData("Label", 3f, 26f, 32f)]
    [InlineData("Caption", 1f, 12f, 16f)]
    [InlineData("Caption", 1.3f, 15.599999f, 20.8f)]
    [InlineData("Caption", 2f, 24f, 32f)]
    [InlineData("Caption", 3f, 24f, 32f)]
    [InlineData("TitleSmall", 1f, 15f, 20f)]
    [InlineData("TitleSmall", 1.3f, 18.6f, 24.8f)]
    [InlineData("TitleSmall", 2f, 24f, 32f)]
    [InlineData("TitleSmall", 3f, 24f, 32f)]
    [InlineData("LabelSmall", 1f, 11f, 15f)]
    [InlineData("LabelSmall", 1.3f, 14.299999f, 19.5f)]
    [InlineData("LabelSmall", 2f, 22f, 30f)]
    [InlineData("LabelSmall", 3f, 22f, 30f)]
    [InlineData("Overline", 1f, 10f, 14f)]
    [InlineData("Overline", 1.3f, 11.799999f, 16.519999f)]
    [InlineData("Overline", 2f, 14f, 19.6f)]
    [InlineData("Overline", 3f, 14f, 19.6f)]
    public void TheHandoffsRoles_GrowByTheirOwnGrowthUpToTheirCeiling(string role, float factor, float size, float lineHeight)
    {
        var style = Roles[role];

        style.ScaledSize(Factor(factor)).Should().Be(size);
        style.ScaledLineHeight(Factor(factor)).Should().Be(lineHeight);
    }

    [Fact]
    public void ALinearGrowth_LeavesTheTrackingAsItIs()
    {
        Roles["Display"].ScaledTracking(Factor(2)).Should().Be(-0.4f);
        Roles["Overline"].ScaledTracking(Factor(3)).Should().Be(1f);
    }

    [Fact]
    public void TheHandoffsLargestSizes_AreTheirColumnAtAFactorOfTwo()
    {
        var largest = new[] { ("Display", 39.1f), ("Heading", 39.2f), ("Title", 32f), ("TitleSmall", 24f), ("BodyL", 34f),
            ("BodyM", 30f), ("Label", 26f), ("Caption", 24f), ("LabelSmall", 22f), ("Overline", 14f) };

        foreach (var (role, size) in largest)
            Roles[role].ScaledSize(Factor(2)).Should().Be(size, role);
    }

    [Fact]
    public void ASizeIsRoundedToNoStep()
    {
        // A half-dp step wrote 36.5 here, and the browser computes 36.55: the two targets disagreed by construction.
        var display = new TypeStyle(34, 40, FontWeight.Bold, 0, TypeScaling.Linear(0.3f, 1.15f));

        display.ScaledSize(Factor(1.25f)).Should().Be(36.550003f);
    }

    [Fact]
    public void TheFactorIsNeverReadUnderAHalf()
    {
        Roles["BodyL"].ScaledSize(Factor(0.2f)).Should().Be(8.5f);
        Roles["BodyL"].ScaledLineHeight(Factor(0.2f)).Should().Be(12f);
    }

    [Theory]
    [InlineData(0.2f, 6.5f, 8.25f)]
    [InlineData(1.15f, 14.95f, 18.975f)]
    [InlineData(1.237f, 16.081f, 20.4105f)]
    [InlineData(3f, 16.9f, 21.449999f)]
    public void AThirteenOnSixteenAndAHalf_ScalesAsMeasured(float factor, float size, float lineHeight)
    {
        var style = new TypeStyle(13, 16.5f, FontWeight.Regular, 0, TypeScaling.Linear(1, 1.3f));

        style.ScaledSize(Factor(factor)).Should().Be(size);
        style.ScaledLineHeight(Factor(factor)).Should().Be(lineHeight);
    }

    [Fact]
    public void AStyleThatStatesNothing_GrowsByThePlatformsCurve()
    {
        var style = TypeStyle.OfSize(16, FontWeight.Regular, 0f, TypeScaling.Platform);

        style.Scaling.Should().Be(TypeScaling.Platform).And.Be(default(TypeScaling));
        style.ScaledSize(Factor(1.5f)).Should().Be(24f);
        style.ScaledLineHeight(Factor(1.5f)).Should().Be(30f);
        style.ScaledSize(Factor(3)).Should().Be(48f, "no ceiling the vocabulary chose keeps a person from the size they asked for");
    }

    [Fact]
    public void AFixedStyle_IsSetAtItsOwnSizeAtEveryTextSize()
    {
        var fixedStyle = new TypeStyle(12, 16, FontWeight.Regular, 0.2f, TypeScaling.Fixed);

        fixedStyle.ScaledSize(Factor(2)).Should().Be(12f);
        fixedStyle.ScaledLineHeight(Factor(2)).Should().Be(16f);
        TypeScaling.Fixed.Should().Be(TypeScaling.Linear(0, 1));
    }

    // ---- The platform's own function ---------------------------------------------------------------------

    /// <summary>Android's converter at a font scale of 1.3, as far as these two sizes go: 14 scaled pixels become 18.8 and
    /// 45 stay 45, which no factor says.</summary>
    private static readonly TypeScale Android13 =
        TypeScale.OfPlatform(1.3f, size => size switch { 14 => 18.8f, 45 => 45f, _ => size * 1.3f });

    [Fact]
    public void APlatformFunction_SetsAPlatformStyleAtItsAnswerAndTheLineBoxAtItsRatio()
    {
        var body = new TypeStyle(14, 20, FontWeight.Regular, 0.25f, TypeScaling.Platform);
        var display = new TypeStyle(45, 52, FontWeight.Regular, 0, TypeScaling.Platform);

        body.ScaledSize(Android13).Should().Be(18.8f);
        body.ScaledLineHeight(Android13).Should().Be(26.857143f, "20 × 18.8 / 14");
        body.ScaledTracking(Android13).Should().Be(0.33571428f, "the tracking keeps its ratio to the size, as em does");
        display.ScaledSize(Android13).Should().Be(45f, "and not the 58.5 a factor of 1.3 would give");
        display.ScaledLineHeight(Android13).Should().Be(52f);
    }

    [Fact]
    public void ALinearStyle_IgnoresThePlatformsFunction()
    {
        var body = new TypeStyle(14, 20, FontWeight.Regular, 0, TypeScaling.Linear(1, 2));

        body.ScaledSize(Android13).Should().Be(18.199999f, "14 × 1.3, whatever the platform would answer");
    }

    // ---- Stops -------------------------------------------------------------------------------------------

    [Fact]
    public void AppleBody_IsSetAtItsTableAtAllTwelveTextSizes()
    {
        var sizes = new float[] { 14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53 };
        var lines = new float[] { 19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62 };

        for (var i = 0; i < AppleFactors.Length; i++)
        {
            Body.ScaledSize(Factor(AppleFactors[i])).Should().Be(sizes[i], $"size at text size {i}");
            Body.ScaledLineHeight(Factor(AppleFactors[i])).Should().Be(lines[i], $"line box at text size {i}");
        }
    }

    [Fact]
    public void AppleLargeTitle_IsSetAtItsTableAtAllTwelveTextSizes()
    {
        var sizes = new float[] { 31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60 };
        var lines = new float[] { 38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70 };

        for (var i = 0; i < AppleFactors.Length; i++)
        {
            LargeTitle.ScaledSize(Factor(AppleFactors[i])).Should().Be(sizes[i], $"size at text size {i}");
            LargeTitle.ScaledLineHeight(Factor(AppleFactors[i])).Should().Be(lines[i], $"line box at text size {i}");
        }
    }

    [Fact]
    public void AppleCaption2_DoesNotGrowAtTheSmallSizes()
    {
        Caption2.ScaledSize(Factor(14f / 17)).Should().Be(11f);
        Caption2.ScaledLineHeight(Factor(14f / 17)).Should().Be(13f);
        Caption2.ScaledSize(Factor(1)).Should().Be(11f);
        Caption2.ScaledLineHeight(Factor(1)).Should().Be(13f);
        Caption2.ScaledSize(Factor(53f / 17)).Should().Be(40f);
        Caption2.ScaledLineHeight(Factor(53f / 17)).Should().Be(48f);
    }

    [Fact]
    public void AStyleThatGrowsByStops_IsSetOnTheLineBetweenTwoStopsAndAtTheEndsPastThem()
    {
        Body.ScaledSize(Factor(1.25f)).Should().Be(21.25f);
        Body.ScaledLineHeight(Factor(1.25f)).Should().Be(26.375f);
        Body.ScaledSize(Factor(0.5f)).Should().Be(14f);
        Body.ScaledLineHeight(Factor(0.5f)).Should().Be(19f);
        Body.ScaledSize(Factor(4)).Should().Be(53f);
        Body.ScaledLineHeight(Factor(4)).Should().Be(62f);
    }

    [Fact]
    public void AnythingThatTheTableStatesAtOne_IsTheStylesOwn()
    {
        var table = TypeScaling.Stops(new TypeStop(0.5f, 10, 12), new TypeStop(1, 16, 20), new TypeStop(2, 24, 28));
        var style = new TypeStyle(16, 20, FontWeight.Regular, 0, table);

        style.ScaledSize(Factor(0.75f)).Should().Be(13f);
        style.ScaledLineHeight(Factor(0.75f)).Should().Be(16f);
        style.ScaledSize(Factor(1)).Should().Be(16f);
        style.ScaledSize(Factor(1.5f)).Should().Be(20f);
        style.ScaledLineHeight(Factor(1.5f)).Should().Be(24f);
        style.ScaledTracking(Factor(1.5f)).Should().Be(0f);
    }

    [Fact]
    public void AStylesTrackingFollowsItsSizeByStops()
    {
        var style = new TypeStyle(17, 22, FontWeight.Regular, 0.34f, Body.Scaling);

        style.ScaledTracking(Factor(53f / 17)).Should().BeApproximately(0.34f * 53 / 17, 1e-5f, "em keeps its ratio to the size");
    }

    [Fact]
    public void ATableAtTheWrongSizeForItsStyle_IsRefused()
    {
        var table = TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36));

        var act = () => new TypeStyle(16, 22, FontWeight.Regular, 0, table);

        act.Should().Throw<ArgumentException>().WithMessage("*stop at a factor of 1 is 17 on 22, and the style is 16 on 22*");
        var wrongLine = () => new TypeStyle(17, 20, FontWeight.Regular, 0, table);
        wrongLine.Should().Throw<ArgumentException>().WithMessage("*17 on 22, and the style is 17 on 20*");
    }

    [Fact]
    public void ASizeChangedByWithSize_ScalesTheTable()
    {
        var doubled = Body.WithSize(34);

        doubled.Size.Should().Be(34f);
        doubled.LineHeight.Should().Be(44f);
        doubled.ScaledSize(Factor(1)).Should().Be(34f);
        doubled.ScaledSize(Factor(53f / 17)).Should().Be(106f, "each stop scales by the same ratio");
        doubled.ScaledLineHeight(Factor(53f / 17)).Should().Be(124f);
    }

    [Fact]
    public void WithStops_BuildsAStyleFromItsTable()
    {
        var style = TypeStyle.OfSize(1, FontWeight.Medium, 0.1f, TypeScaling.Platform).WithStops(
            new TypeStop(1, 17, 22), new TypeStop(2, 30, 36));

        style.Size.Should().Be(17f);
        style.LineHeight.Should().Be(22f);
        style.Weight.Should().Be(FontWeight.Medium);
        style.Tracking.Should().Be(0.1f);
        style.ScaledSize(Factor(1.5f)).Should().Be(23.5f);
    }

    [Fact]
    public void AFluidSize_IsRefusedForAStyleThatGrowsByStops()
    {
        var act = () => Body.WithFluidSize(34, 4.2f, 54);

        act.Should().Throw<InvalidOperationException>().WithMessage("*grows by stops*");
    }

    [Theory]
    [InlineData(12f)]
    [InlineData(14f)]
    [InlineData(15f)]
    [InlineData(20f)]
    public void AppleCaption2_ResizedToASizeStaysInOrder_AndItsFlatRowsStayFlat(float size)
    {
        // Caption 2 states 11/13 at four sizes: a line box rounded at the stop at 1 and not at its neighbours broke the table.
        var resized = Caption2.WithSize(size);

        resized.Size.Should().Be(size);
        resized.ScaledSize(Factor(1)).Should().Be(size);
        resized.ScaledLineHeight(Factor(1)).Should().Be(resized.LineHeight);
        var table = resized.Scaling.Table!;
        for (var i = 1; i < table.Count; i++)
        {
            table[i].Size.Should().BeGreaterThanOrEqualTo(table[i - 1].Size);
            table[i].LineHeight.Should().BeGreaterThanOrEqualTo(table[i - 1].LineHeight);
        }

        table.Take(4).Select(stop => stop.Size).Distinct().Should().Equal([size], "the stops that were the style's own size are the new size, exactly");
        table.Take(4).Select(stop => stop.LineHeight).Distinct().Should().HaveCount(1, "and a flat row stays flat");
    }

    // ---- The refusals ------------------------------------------------------------------------------------

    [Fact]
    public void ALinearGrowthThatCannotBe_IsRefusedNamingTheArgument()
    {
        var tooFast = () => TypeScaling.Linear(2.5f, 2);
        var negative = () => TypeScaling.Linear(-1, 2);
        var infinite = () => TypeScaling.Linear(float.PositiveInfinity);
        var low = () => TypeScaling.Linear(1, 0.5f);
        var notANumber = () => TypeScaling.Linear(1, float.NaN);

        tooFast.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("growth")
            .WithMessage("*past 2 the size is negative at the smallest factor, 0.5*");
        var gone = () => TypeScaling.Linear(2f);
        gone.Should().Throw<ArgumentOutOfRangeException>("at a factor of 0.5 a growth of 2 leaves a size of 0").WithParameterName("growth");
        TypeScaling.Linear(1.9f).Growth.Should().Be(1.9f, "WinUI's own growths are under 2");
        negative.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("growth");
        infinite.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("growth");
        low.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("ceiling");
        notANumber.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("ceiling");
    }

    [Fact]
    public void ATableThatCannotBe_IsRefusedSayingWhatIsWrong()
    {
        var empty = () => TypeScaling.Stops();
        var noOne = () => TypeScaling.Stops(new TypeStop(0.8f, 14, 19), new TypeStop(1.2f, 19, 24));
        var zero = () => TypeScaling.Stops(new TypeStop(0, 14, 19), new TypeStop(1, 17, 22));
        var descending = () => TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(0.9f, 14, 19));
        var repeated = () => TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(1, 18, 23));
        var smaller = () => TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 16, 30));
        var shorter = () => TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 20));
        var noSize = () => TypeScaling.Stops(new TypeStop(1, 0, 22));
        var noLine = () => TypeScaling.Stops(new TypeStop(1, 17, float.NaN));

        empty.Should().Throw<ArgumentException>().WithMessage("A table of stops needs at least one stop.*");
        noOne.Should().Throw<ArgumentException>().WithMessage("The table states no size at a factor of 1.*");
        zero.Should().Throw<ArgumentException>().WithMessage("Stop 0 states a factor that is not a finite number above 0.*");
        descending.Should().Throw<ArgumentException>().WithMessage("The factors of the stops must strictly ascend, and stop 1 does not.*");
        repeated.Should().Throw<ArgumentException>().WithMessage("The factors of the stops must strictly ascend, and stop 1 does not.*");
        smaller.Should().Throw<ArgumentException>().WithMessage("A size must not be smaller than the one before it, and stop 1's is.*");
        shorter.Should().Throw<ArgumentException>().WithMessage("A line height must not be smaller than the one before it, and stop 1's is.*");
        noSize.Should().Throw<ArgumentException>().WithMessage("Stop 0 states a size that is not a finite number above 0.*");
        noLine.Should().Throw<ArgumentException>().WithMessage("Stop 0 states a line height that is not a finite number above 0.*");
    }

    [Fact]
    public void ATypeScaleThatCannotBe_IsRefusedNamingTheFactor()
    {
        var zero = () => TypeScale.Proportional(0);
        var notANumber = () => TypeScale.OfPlatform(float.NaN, size => size);
        var infinite = () => TypeScale.Proportional(float.PositiveInfinity);
        var noFunction = () => TypeScale.OfPlatform(1.3f, null!);

        zero.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("factor");
        notANumber.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("factor");
        infinite.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("factor");
        noFunction.Should().Throw<ArgumentNullException>();
    }

    // ---- Equality ----------------------------------------------------------------------------------------

    [Fact]
    public void TwoScalingsWithTheSameTable_AreEqual()
    {
        var one = TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36));
        var another = TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36));
        var different = TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 31, 36));

        one.Should().Be(another);
        one.GetHashCode().Should().Be(another.GetHashCode());
        one.Should().NotBe(different);
        TypeScaling.Linear(1).Should().Be(TypeScaling.Linear(1, float.PositiveInfinity));
        TypeScaling.Linear(1, 2).Should().NotBe(TypeScaling.Linear(1, 3));
        TypeScaling.Platform.Should().NotBe(TypeScaling.Fixed);
        Roles["BodyL"].Should().Be(new TypeStyle(17, 24, FontWeight.Regular, 0, TypeScaling.Linear(1, 2)));
    }

    [Fact]
    public void TwoTypeScalesAreEqualWhenTheirFactorsAndTheirFunctionAre()
    {
        Func<float, float> function = size => size * 2;

        TypeScale.Proportional(1.3f).Should().Be(TypeScale.Proportional(1.3f));
        TypeScale.None.Should().Be(TypeScale.Proportional(1));
        TypeScale.OfPlatform(1.3f, function).Should().Be(TypeScale.OfPlatform(1.3f, function));
        TypeScale.OfPlatform(1.3f, function).Should().NotBe(TypeScale.OfPlatform(1.3f, size => size * 2));
        TypeScale.OfPlatform(1.3f, function).Should().NotBe(TypeScale.Proportional(1.3f));
        TypeScale.Proportional(1.3f).Should().NotBe(TypeScale.Proportional(1.5f));
        TypeScale.None.Factor.Should().Be(1f);
    }

    [Fact]
    public void ATypeScaleThatHasNoFunction_AnswersTheSizeTimesTheFactor()
    {
        TypeScale.Proportional(1.5f).SizeOf(16).Should().Be(24f);
        TypeScale.None.SizeOf(17).Should().Be(17f);
        Android13.SizeOf(14).Should().Be(18.8f);
    }

    // ---- A size that follows the window ------------------------------------------------------------------

    [Theory]
    [InlineData(400f, 51f, 63.75f)]
    [InlineData(1500f, 62.999996f, 78.74999f)]
    [InlineData(2400f, 81f, 101.25f)]
    public void AFluidHeading_GrowsAtItsTwoEnds(float window, float size, float lineHeight)
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);

        var drawn = heading.AtWindow(window, Factor(1.5f));

        drawn.Size.Should().Be(size);
        drawn.LineHeight.Should().Be(lineHeight, "the style's ratio to the size");
        drawn.Fluid.Should().BeNull();
    }

    [Fact]
    public void AFluidHeadingResolvedAtAWindow_IsNotGrownASecondTimeByTheTextService()
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);

        var drawn = heading.AtWindow(1500, Factor(1.5f));

        drawn.Scaling.Should().Be(TypeScaling.Fixed);
        drawn.ScaledSize(Factor(1.5f)).Should().Be(drawn.Size);
        drawn.ScaledLineHeight(Factor(1.5f)).Should().Be(drawn.LineHeight);
    }

    [Fact]
    public void AFluidHeading_GrowsItsEndsByThePlatformsFunction()
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(14, 4.2f, 45);

        heading.AtWindow(100, Android13).Size.Should().Be(18.8f, "the floor is the platform's answer for 14");
        heading.AtWindow(5000, Android13).Size.Should().Be(45f, "and the ceiling its answer for 45");
    }

    [Fact]
    public void AStyleWithNoWindow_IsSetAtItsCeilingGrown()
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);

        heading.ScaledSize(Factor(1.5f)).Should().Be(81f);
    }

    [Fact]
    public void AStyleThatIsNotFluid_ComesBackFromAtWindowForTheTextServiceToGrow()
    {
        var body = Roles["BodyL"];

        body.AtWindow(400, Factor(2)).Should().Be(body);
    }

    // ---- The value types the vocabulary hands every frame ------------------------------------------------

    [Fact]
    public void ASystemSettingsRecord_RefusesNoTypeScale()
    {
        var act = () => new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = null!,
        };

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void TwoReadsOfTheSameTextSize_AreEqualRecords()
    {
        Func<float, float> platform = size => size * 1.3f;
        SystemSettings Read() => new()
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false,
            TypeScale = TypeScale.OfPlatform(1.3f, platform),
        };

        Read().Should().Be(Read());
    }
}
