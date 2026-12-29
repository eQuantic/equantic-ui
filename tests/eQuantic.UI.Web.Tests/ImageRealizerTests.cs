using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>Spec A11 web lowering: explicitly sized img, object-fit, rrect clip, alt semantics.</summary>
public class ImageRealizerTests
{
    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    [Fact]
    public void Image_LowersToASizedImg_WithFitAndClip()
    {
        var node = Render(new Primitives.Image("/avatars/ana.jpg", 96, 64, ImageFit.Cover, "Ana",
            cornerRadius: new CornerRadii(Radius.Md)));

        node.Tag.Should().Be("img");
        node.Attributes["src"].Should().Be("/avatars/ana.jpg");
        node.Attributes["alt"].Should().Be("Ana");
        var style = node.Attributes["style"]!;
        style.Should().Contain("width: 96px");
        style.Should().Contain("height: 64px");
        style.Should().Contain("object-fit: cover");
        style.Should().Contain("border-radius: 10px");
    }

    [Fact]
    public void ContainAndStretch_MapToTheCssKeywords()
    {
        Render(new Primitives.Image("/a.png", 10, 10, ImageFit.Contain))
            .Attributes["style"].Should().Contain("object-fit: contain");
        Render(new Primitives.Image("/a.png", 10, 10, ImageFit.Stretch))
            .Attributes["style"].Should().Contain("object-fit: fill");
    }

    [Fact]
    public void DecorativeImage_KeepsEmptyAlt()
    {
        Render(new Primitives.Image("/bg.png", 10, 10)).Attributes["alt"].Should().Be("");
    }

    [Fact]
    public void AThemedPair_ShipsBothArtworks_AndLetsCssPickOne()
    {
        // Colors switch by mode through a ColorToken; artwork cannot, so the pair lives on the
        // node and the generated .eq-themed-* rules choose — the OS preference by default, the
        // app's forced data-theme when it set one. No branch in app code, no mode question.
        var node = Render(new Primitives.Image("/assets/logo.svg", 97, 26, ImageFit.Contain, "eQuantic",
            darkSource: "/assets/logo-dark.svg"));

        node.Tag.Should().Be("span");
        node.Children.Should().HaveCount(2);
        node.Children[0].Attributes["src"].Should().Be("/assets/logo.svg");
        node.Children[0].Attributes["class"].Should().Contain("eq-themed-light");
        node.Children[1].Attributes["src"].Should().Be("/assets/logo-dark.svg");
        node.Children[1].Attributes["class"].Should().Contain("eq-themed-dark");
        // Both keep the same slot geometry — a pair is one image, drawn twice.
        node.Children[1].Attributes["style"].Should().Be(node.Children[0].Attributes["style"]);
    }

    [Fact]
    public void WithoutADarkSource_ItStaysASingleImg()
    {
        Render(new Primitives.Image("/photo.jpg", 40, 40)).Tag.Should().Be("img");
    }

    /// <summary>A round 220 frame of a portrait, held at (0.3, 0.7) and zoomed 1.5, as the issue
    /// measures it (#1785).</summary>
    private static Primitives.Image Framed(float zoom = 1.5f) => new("/portraits/francine.jpg", 220, 220, ImageFit.Cover, "Francine",
        cornerRadius: new CornerRadii(110),
        focalPoint: new Point(0.3f, 0.7f),
        zoom: zoom);

    [Fact]
    public void AFocalPoint_IsTheObjectPosition()
    {
        var node = Render(Framed(zoom: 1f));

        node.Tag.Should().Be("img", "with no zoom nothing overflows the element, and no frame is needed");
        node.Attributes["style"].Should().Contain("object-position: 30% 70%").And.Contain("border-radius: 110px")
            .And.NotContain("transform");
    }

    [Fact]
    public void AZoom_ScalesAroundTheFocalPoint_InsideAFrameThatClips()
    {
        var frame = Render(Framed());

        frame.Tag.Should().Be("span");
        frame.Attributes["style"].Should().Contain("display: block").And.Contain("width: 220px")
            .And.Contain("overflow: hidden").And.Contain("border-radius: 110px");
        var picture = frame.Children.Should().ContainSingle().Which;
        picture.Tag.Should().Be("img");
        picture.Attributes["style"].Should().Contain("object-fit: cover").And.Contain("object-position: 30% 70%")
            .And.Contain("transform: scale(1.5)").And.Contain("transform-origin: 30% 70%")
            .And.NotContain("border-radius", "the frame clips, and carries the radius");
    }

    [Fact]
    public void TheDefaults_WriteWhatAnImageAlwaysWrote()
    {
        Render(new Primitives.Image("/photo.jpg", 40, 40)).Attributes["style"]
            .Should().NotContain("object-position").And.NotContain("transform");
    }

    /// <summary>SSR and the client style the framed picture ONE way: the classes are cross-pinned with
    /// <c>image-framing-parity.spec.ts</c>, which asserts the same strings for the same node.</summary>
    [Fact]
    public void TheFramedPicture_CarriesTheClassesTheTwinProduces()
    {
        var frame = WebRealizer.Lower(Framed(), PhotonTheme.Instance, TypeScale.None, new StyleSink()).Render();

        frame.Attributes.GetValueOrDefault("class").Should().Be("eq-12dgucd eq-16x7aca eq-1fusabo eq-bo3n4y eq-lc8w9s eq-mbtjfn");
        frame.Children[0].Attributes.GetValueOrDefault("class").Should().Be("eq-ink eq-12dgucd eq-16x7aca eq-18isjz0 eq-19qisgk eq-1cnz5gh eq-1fusabo eq-racph6");
    }

    // -- The box, written before the file arrives (#682) ---------------------------------------------

    private static Primitives.ImageSource Photograph => new("/photo.jpg", 1200, 900);

    /// <summary>The style's declarations, one per property.</summary>
    private static Dictionary<string, string> Declarations(HtmlNode node) =>
        node.Attributes["style"]!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(declaration => declaration.Split(':', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim());

    private static Dictionary<string, string> BoxOf(Primitives.Image image)
    {
        var declarations = Declarations(Render(image));
        declarations.Remove("object-fit");
        return declarations;
    }

    [Fact]
    public void TwoNumbers_WriteWhatTheyWrote_AndABlockThatIsRigid() =>
        BoxOf(new Primitives.Image("/a.png", 320, 200)).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["display"] = "block", ["width"] = "320px", ["height"] = "200px", ["flex-shrink"] = "0",
        });

    [Fact]
    public void ASizeAlone_AsANumber_IsBothSizesInPixels()
    {
        BoxOf(new Primitives.Image(new Primitives.ImageSource("/a.png", 1080, 1447), 540))
            .Should().Contain("width", "540px").And.Contain("height", "723.5px").And.NotContainKey("aspect-ratio");
        BoxOf(new Primitives.Image(new Primitives.ImageSource("/logo.svg", 132, 35), height: 28))
            .Should().Contain("height", "28px").And.Contain("width", "105.6px");
        BoxOf(new Primitives.Image(new Primitives.ImageSource("/a.png", 240, 160)))
            .Should().Contain("width", "240px").And.Contain("height", "160px").And.Contain("flex-shrink", "0");
    }

    [Fact]
    public void AFillAlone_TakesTheOtherAxisFromTheRatio_AndNoLineStretchesIt()
    {
        BoxOf(new Primitives.Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5)).Should()
            .BeEquivalentTo(new Dictionary<string, string>
            {
                ["display"] = "block", ["width"] = "100%", ["height"] = "fit-content", ["aspect-ratio"] = "0.8",
                ["min-width"] = "0",
            });
        BoxOf(new Primitives.Image(Photograph, height: SizeValue.Fill)).Should()
            .Contain("height", "100%").And.Contain("width", "fit-content").And.Contain("min-height", "0")
            .And.Contain("aspect-ratio", "1.3333").And.NotContainKey("flex-shrink");
        BoxOf(new Primitives.Image(Photograph, SizeValue.WindowMinus(200), aspectRatio: 4f / 5)).Should()
            .Contain("width", "calc(100vw - 200px)").And.Contain("height", "fit-content").And.NotContainKey("min-width");
    }

    [Fact]
    public void BothGiven_WithOneNotANumber_KeepTheRatio_OrTakeNothingFromThePicture()
    {
        BoxOf(new Primitives.Image(Photograph, SizeValue.Fill, 200)).Should()
            .Contain("width", "100%").And.Contain("height", "200px").And.Contain("aspect-ratio", "1.3333")
            .And.Contain("flex-shrink", "0").And.NotContainKey("contain");
        BoxOf(new Primitives.Image("/a.png", SizeValue.Fill, SizeValue.Fill)).Should()
            .Contain("contain", "size").And.NotContainKey("aspect-ratio").And.Contain("min-width", "0")
            .And.Contain("min-height", "0");
    }

    /// <summary>A height that fills with the width left out has nothing to bound it where the column takes its height from
    /// its content, and the picture decided it once it arrived: it takes nothing from the picture, and states the size the
    /// source states in its place, the rectangle Photon measures there.</summary>
    [Fact]
    public void AHeightThatFillsAlone_TakesNoExtentFromTheFileThatArrives()
    {
        BoxOf(new Primitives.Image(Photograph, height: SizeValue.Fill)).Should()
            .Contain("contain", "size").And.Contain("contain-intrinsic-size", "1200px 900px");
        BoxOf(new Primitives.Image(Photograph, height: SizeValue.Fill, aspectRatio: 4f / 5)).Should()
            .Contain("contain", "size").And.Contain("contain-intrinsic-size", "1200px 1500px");
        BoxOf(new Primitives.Image("/a.png", height: SizeValue.Fill, aspectRatio: 4f / 5)).Should()
            .Contain("contain", "size").And.NotContainKey("contain-intrinsic-size");
        Declarations(Render(new Primitives.Image(Photograph, height: SizeValue.Fill, zoom: 1.5f))).Should()
            .Contain("contain", "size").And.Contain("contain-intrinsic-size", "1200px 900px");
    }

    /// <summary>A window less an inset is a height the browser knows before any file, and a width given is not the file's.</summary>
    [Fact]
    public void WhereTheHeightIsKnownOrTheWidthGiven_NothingIsContained()
    {
        foreach (var image in new[]
        {
            new Primitives.Image(Photograph, height: SizeValue.WindowMinus(200)),
            new Primitives.Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5),
            new Primitives.Image(Photograph, SizeValue.Fill, SizeValue.Fill),
            new Primitives.Image(Photograph, 320, SizeValue.Fill),
        })
            BoxOf(image).Should().NotContainKey("contain").And.NotContainKey("contain-intrinsic-size");
    }

    [Fact]
    public void TheRatio_IsNeverAutoAndNoAttributeStatesASize()
    {
        var node = Render(new Primitives.Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5));

        node.Attributes["style"].Should().NotContain("auto");
        node.Attributes.Should().NotContainKey("width").And.NotContainKey("height");
    }

    [Fact]
    public void AZoomedFillingPicture_HasABlockFrame_AndFillsIt()
    {
        var frame = Render(new Primitives.Image(Photograph, SizeValue.Fill, cornerRadius: new CornerRadii(24),
            zoom: 1.5f, aspectRatio: 4f / 5));

        Declarations(frame).Should().Contain("display", "block").And.Contain("width", "100%")
            .And.Contain("height", "fit-content").And.Contain("aspect-ratio", "0.8").And.Contain("overflow", "hidden")
            .And.ContainKey("border-radius").And.NotContainKey("object-fit");
        var picture = Declarations(frame.Children.Should().ContainSingle().Which);
        picture.Should().Contain("width", "100%").And.Contain("height", "100%").And.Contain("display", "block")
            .And.ContainKey("transform").And.NotContainKey("border-radius");
    }

    [Fact]
    public void ADarkPair_InAFillingBox_CarriesOneStyle()
    {
        var pair = Render(new Primitives.Image(Photograph, SizeValue.Fill,
            darkSource: new Primitives.ImageSource("/photo-dark.jpg", 1200, 900)));

        pair.Children.Should().HaveCount(2);
        pair.Children[1].Attributes["style"].Should().Be(pair.Children[0].Attributes["style"]);
        pair.Children[1].Attributes["src"].Should().Be("/photo-dark.jpg");
    }

    // -- The line's axis (#682, the boxes' own defect is #3006) --------------------------------------

    private static Row Line(VisualNode image)
    {
        var row = new Row(gap: 0);
        row.Add(image);
        return row;
    }

    private static Column Stack(VisualNode image)
    {
        var column = new Column(gap: 0);
        column.Add(image);
        return column;
    }

    private static Dictionary<string, string> ItemOf(VisualNode line) =>
        Declarations(Render(line).Children.Should().ContainSingle().Which);

    /// <summary>A side that is a number holds an image rigid on the line's axis alone: across it, the line takes
    /// nothing from that side, and a fill beside it gives room back.</summary>
    [Fact]
    public void ANumber_HoldsAnImageRigid_OnTheLinesAxisAlone()
    {
        var wide = () => new Primitives.Image(Photograph, SizeValue.Fill, 200);
        ItemOf(Line(wide())).Should().NotContainKey("flex-shrink").And.Contain("min-width", "0");
        ItemOf(Stack(wide())).Should().Contain("flex-shrink", "0");

        var tall = () => new Primitives.Image(Photograph, 200, SizeValue.Fill);
        ItemOf(Line(tall())).Should().Contain("flex-shrink", "0");
        ItemOf(Stack(tall())).Should().NotContainKey("flex-shrink").And.Contain("min-height", "0");
    }

    /// <summary>A size taken from the window is one the line may not squeeze either: a browser shrank the picture before
    /// its file arrived and not after, and Photon never did.</summary>
    [Fact]
    public void AWindowSize_IsRigidOnItsLine()
    {
        ItemOf(Line(new Primitives.Image(Photograph, SizeValue.WindowMinus(300)))).Should().Contain("flex-shrink", "0");
        ItemOf(Stack(new Primitives.Image(Photograph, height: SizeValue.WindowMinus(100)))).Should().Contain("flex-shrink", "0");
        ItemOf(Stack(new Primitives.Image(Photograph, 200, SizeValue.WindowMinus(100)))).Should().Contain("flex-shrink", "0");
    }

    /// <summary>A size derived from the other is a number too.</summary>
    [Fact]
    public void ADerivedNumber_IsRigidOnItsLineAsAGivenOne()
    {
        var logo = () => new Primitives.Image(Photograph, height: 150);
        ItemOf(Line(logo())).Should().Contain("flex-shrink", "0");
        ItemOf(Stack(logo())).Should().Contain("flex-shrink", "0");
    }

    /// <summary>So is a size the ratio derives (<c>fit-content</c>), which Photon holds as it holds a number: a zoomed
    /// picture's frame has no minimum of its own to hold it up, and a column squeezed it to what was left.</summary>
    [Fact]
    public void ASizeTheRatioDerives_IsRigidOnItsLineToo()
    {
        var wide = () => new Primitives.Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5);
        ItemOf(Stack(wide())).Should().Contain("flex-shrink", "0");
        ItemOf(Line(wide())).Should().NotContainKey("flex-shrink");

        var tall = () => new Primitives.Image(Photograph, height: SizeValue.Fill);
        ItemOf(Line(tall())).Should().Contain("flex-shrink", "0");
        ItemOf(Stack(tall())).Should().NotContainKey("flex-shrink");
    }

    [Fact]
    public void AZoomedPicturesFrame_AnswersForTheLineAsThePictureWould()
    {
        var zoomed = () => new Primitives.Image(Photograph, SizeValue.Fill, 200, zoom: 1.5f);
        ItemOf(Line(zoomed())).Should().NotContainKey("flex-shrink");
        ItemOf(Stack(zoomed())).Should().Contain("flex-shrink", "0");
    }

    [Fact]
    public void AControlAroundAFillingImage_FillsWithIt()
    {
        var control = Render(new Pressable(new Primitives.Image(Photograph, SizeValue.Fill), () => { }));

        control.Attributes["style"].Should().Contain("width: 100%");
    }
}
