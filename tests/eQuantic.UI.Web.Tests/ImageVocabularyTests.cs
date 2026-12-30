using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An image takes the width it is given (#682): the box that follows from its two sizes and its aspect, the source
/// that carries the size its file states, and what is refused where it is built. The twin's answers are the
/// conformance suite's, and each target's layout is its own suite's.
/// </summary>
public class ImageVocabularyTests
{
    private static ImageSource Photograph => new("/images/caregiver.webp", 1080, 1447);
    private static ImageSource Logo => new("/brand/logo.svg", 132, 35);

    // -- The box table (design.md, decision 1) ------------------------------------------------------

    [Fact]
    public void BothSizesGiven_AreTheBox_WhateverTheFilesAspect()
    {
        var image = new Image("/a.png", 320, 200, ImageFit.Contain, "label");

        image.Width.Should().Be(SizeValue.Fixed(320));
        image.Height.Should().Be(SizeValue.Fixed(200));
        image.HeightAt(320).Should().Be(200);
        image.WidthAt(200).Should().Be(320);
        image.Fit.Should().Be(ImageFit.Contain);
        image.Label.Should().Be("label");
    }

    [Fact]
    public void AWidthAlone_DerivesTheHeightFromTheDeclaredAspect()
    {
        var image = new Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5);

        image.Aspect.Should().Be(4f / 5);
        image.HeightAt(600).Should().Be(750);
        image.Height.Should().Be(SizeValue.Hug);
    }

    [Fact]
    public void AWidthAlone_DerivesTheHeightFromTheSourcesOwnAspect_WhereNoneIsDeclared()
    {
        var image = new Image(Photograph, 540);

        image.Aspect.Should().Be(1080f / 1447);
        image.HeightAt(540).Should().Be(540 / (1080f / 1447));
    }

    [Fact]
    public void AHeightAlone_DerivesTheWidth()
    {
        var image = new Image(Logo, height: 28);

        image.Width.Should().Be(SizeValue.Hug);
        image.WidthAt(28).Should().Be(28 * (132f / 35));
        image.WidthAt(28).Should().BeApproximately(105.6f, 0.001f);
    }

    [Fact]
    public void NeitherSize_IsTheSourcesOwn_AndItsHeightItsWidthOverTheAspect()
    {
        var image = new Image(new ImageSource("/a.png", 240, 160));

        image.Source.Width.Should().Be(240);
        image.HeightAt(image.Source.Width).Should().Be(160);
    }

    /// <summary>A fill is not a number: with nothing to fill it derives, as an axis left out does, which is what the
    /// two answers give a realizer.</summary>
    [Fact]
    public void AFill_AnswersTheDerivedSize_AsAnAxisLeftOutDoes()
    {
        var image = new Image(Photograph, SizeValue.Fill, SizeValue.Fill, aspectRatio: 4f / 3);

        image.HeightAt(600).Should().Be(450);
        image.WidthAt(450).Should().Be(600);
    }

    [Fact]
    public void AnImageWithNoAspectAndAFillOnBothAxes_AnswersNoExtentToDerive()
    {
        var image = new Image("/a.png", SizeValue.Fill, SizeValue.Fill);

        image.Aspect.Should().Be(0);
        image.HeightAt(600).Should().Be(0);
        image.WidthAt(600).Should().Be(0);
    }

    [Fact]
    public void ADeclaredRatio_WinsOverTheFiles()
    {
        new Image(Photograph, 300, aspectRatio: 1).HeightAt(300).Should().Be(300);
        new Image(Photograph, 300, aspectRatio: 0).HeightAt(300).Should().Be(300 / (1080f / 1447));
    }

    // -- The source ---------------------------------------------------------------------------------

    [Fact]
    public void ASource_HoldsWhereItIsAndTheSizeItsFileStates()
    {
        var source = new ImageSource("/a.png", 1200, 900);

        source.Location.Should().Be("/a.png");
        source.Width.Should().Be(1200);
        source.Height.Should().Be(900);
        source.Aspect.Should().Be(1200f / 900);
        source.Should().Be(new ImageSource("/a.png", 1200, 900));
    }

    [Fact]
    public void AStringConverts_ToASourceThatStatesNoSize_AndANullStringToNoSource()
    {
        ImageSource? source = "/images/hero.jpg";
        source!.Location.Should().Be("/images/hero.jpg");
        source.Width.Should().Be(0);
        source.Height.Should().Be(0);
        source.Aspect.Should().Be(0);

        string? none = null;
        ImageSource? dark = none;
        dark.Should().BeNull();
        new Image("/a.png", 10, 10, darkSource: none).DarkSource.Should().BeNull();
    }

    // -- The refusals, by exception, parameter and words --------------------------------------------

    public static TheoryData<string, Func<object?>, Type, string, string> Refusals => new()
    {
        {
            "a null location", () => new ImageSource(null!), typeof(ArgumentNullException), "location",
            "Value cannot be null."
        },
        {
            "a negative width", () => new ImageSource("/a.png", -1, 10), typeof(ArgumentOutOfRangeException), "width",
            "A picture's size is zero or more, and finite; 0 is a size not known."
        },
        {
            "an unbounded height", () => new ImageSource("/a.png", 10, float.PositiveInfinity),
            typeof(ArgumentOutOfRangeException), "height",
            "A picture's size is zero or more, and finite; 0 is a size not known."
        },
        {
            "a width with no height", () => new ImageSource("/a.png", 10), typeof(ArgumentException), "height",
            "A picture's size is both numbers or neither: a width of 10 with a height of 0 is half of one."
        },
        {
            "a height with no width", () => new ImageSource("/a.png", 0, 10), typeof(ArgumentException), "width",
            "A picture's size is both numbers or neither: a width of 0 with a height of 10 is half of one."
        },
        {
            "a null source", () => new Image((string)null!, 10, 10), typeof(ArgumentNullException), "source",
            "Value cannot be null."
        },
        {
            "a negative box width", () => new Image("/a.png", -1, 10), typeof(ArgumentOutOfRangeException), "width",
            "A size in dp is zero or more, and finite."
        },
        {
            "an unbounded box height", () => new Image("/a.png", 10, float.NaN), typeof(ArgumentOutOfRangeException),
            "height", "A size in dp is zero or more, and finite."
        },
        {
            "a negative ratio", () => new Image("/a.png", 10, 10, aspectRatio: -1),
            typeof(ArgumentOutOfRangeException), "aspectRatio",
            "An aspect ratio is a width over a height, zero or more and finite; 0 declares none."
        },
        {
            "an unbounded ratio", () => new Image("/a.png", 10, 10, aspectRatio: float.PositiveInfinity),
            typeof(ArgumentOutOfRangeException), "aspectRatio",
            "An aspect ratio is a width over a height, zero or more and finite; 0 declares none."
        },
        {
            "no size at all", () => new Image("/a.png"), typeof(ArgumentException), "width",
            "The image \"/a.png\" has neither a width nor a height, and its source states no size. Give it a width "
            + "or a height, or a source that states its size: a member of Images, or new ImageSource(location, width, height)."
        },
        {
            "no size, a declared ratio", () => new Image("/a.png", aspectRatio: 2), typeof(ArgumentException), "width",
            "The image \"/a.png\" has neither a width nor a height, and its source states no size. Give it a width "
            + "or a height, or a source that states its size: a member of Images, or new ImageSource(location, width, height)."
        },
        {
            "a fill with no aspect", () => new Image("/uploads/7.jpg", SizeValue.Fill), typeof(ArgumentException),
            "aspectRatio",
            "The image \"/uploads/7.jpg\" leaves its height out, and nothing states its aspect. Declare an aspectRatio, "
            + "give the height, or hand it a source that states its size: a member of Images, or "
            + "new ImageSource(location, width, height)."
        },
        {
            "a height with no aspect", () => new Image("/a.png", height: 200), typeof(ArgumentException), "aspectRatio",
            "The image \"/a.png\" leaves its width out, and nothing states its aspect. Declare an aspectRatio, "
            + "give the width, or hand it a source that states its size: a member of Images, or "
            + "new ImageSource(location, width, height)."
        },
        {
            "a dark pair of two shapes",
            () => new Image(new ImageSource("/mark.svg", 180, 40), height: 20,
                darkSource: new ImageSource("/mark-white.svg", 180, 60)),
            typeof(ArgumentException), "darkSource",
            "The dark artwork of \"/mark.svg\" is 180 by 60, and the light one is 180 by 40: one box cannot hold both "
            + "without cropping one of them. Export the two at one shape, or declare an aspectRatio."
        },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void WhatCannotBeAnImage_IsRefused_WhereItIsBuilt(string _, Func<object?> build, Type exception,
        string parameter, string words)
    {
        var refusal = build.Invoking(action => action()).Should().Throw<ArgumentException>().Which;

        refusal.Should().BeOfType(exception);
        refusal.ParamName.Should().Be(parameter);
        refusal.Message.Should().StartWith(words);
    }

    [Theory]
    [InlineData(180f, 40.3f)]
    [InlineData(180f, 39.7f)]
    public void ADarkPairWithinOnePartInAHundred_IsOneShape(float width, float height)
    {
        var build = () => new Image(new ImageSource("/mark.svg", 180, 40), height: 20,
            darkSource: new ImageSource("/mark-white.svg", width, height));

        build.Should().NotThrow();
    }

    [Theory]
    [InlineData(4.5f, 0f, 0f)]
    [InlineData(0f, 90f, 20f)]
    public void ADarkPairOfTwoShapes_InABoxTheAuthorSaid_IsNotCompared(float ratio, float width, float height)
    {
        var build = () => new Image(new ImageSource("/mark.svg", 180, 40),
            width > 0 ? width : default, height > 0 ? height : 20,
            darkSource: new ImageSource("/mark-white.svg", 180, 60), aspectRatio: ratio);

        build.Should().NotThrow();
    }

    [Fact]
    public void ADarkSourceThatStatesNoSize_IsNotCompared() =>
        new Image(new ImageSource("/mark.svg", 180, 40), height: 20, darkSource: "/mark-white.svg")
            .DarkSource!.Location.Should().Be("/mark-white.svg");
}
