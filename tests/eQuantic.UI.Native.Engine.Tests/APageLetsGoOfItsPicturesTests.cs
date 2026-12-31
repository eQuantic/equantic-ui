using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The handoff's A11 Image: what a host keeps decoded follows what it shows (#3421). Every picture was kept until the app closed: a list of
/// photographs grew by some six megabytes for each one that was scrolled past, and a phone closes the app that does. Each
/// picture here is 1024 by 1024, four mebibytes of pixels, whatever the size it is drawn at.
/// </summary>
public class APageLetsGoOfItsPicturesTests
{
    private const int Side = 1024;
    private const long PictureBytes = 4L * Side * Side;
    private const float Width = 300, Height = 600, Row = 200;

    /// <summary>A loader that says how often each source was read. The pictures share their pixels, so a test of a
    /// hundred of them takes the memory of one.</summary>
    private sealed class Photographs : IImageLoader
    {
        private static readonly byte[] Pixels = new byte[PictureBytes];

        public Dictionary<string, int> Reads { get; } = [];
        public int Read => Reads.Values.Sum();

        public RgbaImage? Load(string source)
        {
            Reads[source] = Reads.GetValueOrDefault(source) + 1;
            return source.StartsWith("lost", StringComparison.Ordinal) ? null : new RgbaImage(Side, Side, Pixels);
        }
    }

    private static PhotonHost Open(VisualNode page, Photographs photographs) =>
        new(page, PhotonTheme.Instance, TestSettings.Light, Width, Height) { ImageLoader = photographs, SmoothScroll = false };

    /// <summary>The pictures the next frame draws.</summary>
    private static int Drawn(PhotonHost host, float timeMs = 0)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return builder.Build().Commands.ToArray().Count(command => command.Kind == DrawCommandKind.Texture);
    }

    private static ScrollView Feed(int photographs, string name = "photo", float height = Row)
    {
        var feed = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < photographs; i++) feed.Add(new Image($"{name}-{i}", SizeValue.Fill, height));
        return new ScrollView(feed) { Height = SizeValue.Fill };
    }

    /// <summary>The issue's page: sixty pictures, where the budget holds twenty-four. Down to the end and back up, what is
    /// kept is never past the budget, the pictures on the screen are there, and a frame that shows nothing new reads
    /// nothing.</summary>
    [Fact]
    public void AFeedLongerThanTheBudget_IsScrolledToItsEndAndBack_WithinIt()
    {
        const int feed = 60;
        (feed * PictureBytes).Should().BeGreaterThan(2 * DecodedImageCache.BudgetBytes, "the feed is far past the budget");
        var photographs = new Photographs();
        var host = Open(Feed(feed), photographs);

        Drawn(host).Should().Be(3, "three rows of 200 fill a window of 600");
        photographs.Read.Should().Be(3, "what the window does not show is not decoded");

        float time = 0;
        foreach (var step in new[] { 100f, -100f })
        {
            for (var moved = 0f; moved < feed * Row; moved += 100)
            {
                host.ScrollBy(Width / 2, Height / 2, 0, step);
                Drawn(host, time += 16).Should().BeInRange(3, 4, "the rows in the window are drawn, and no others");
                host.Images.Bytes.Should().BeLessThanOrEqualTo(DecodedImageCache.BudgetBytes);

                var read = photographs.Read;
                Drawn(host, time += 16);
                photographs.Read.Should().Be(read, "a frame that shows nothing new decodes nothing");
            }
        }

        photographs.Reads.Should().HaveCount(feed, "every picture was shown on the way");
        photographs.Reads["photo-0"].Should().Be(2, "it was let go on the way down, and read again at the top");
        photographs.Reads["photo-59"].Should().Be(1, "the last ones were never away");
    }

    /// <summary>A frame drawn with no host, by a caller that keeps its own pictures: the caller ends the frame, and what is
    /// let go is told by what the loader is asked for again. Only what is public is called here.</summary>
    [Fact]
    public void ACacheOfTheCallersOwn_LetsGoAsTheCallerEndsItsFrames()
    {
        var (photographs, cache) = (new Photographs(), new DecodedImageCache());

        for (var i = 0; i < 30; i++) Show(i);
        photographs.Read.Should().Be(30);

        Show(29);
        photographs.Read.Should().Be(30, "the last ones are kept");
        Show(0);
        photographs.Read.Should().Be(31, "thirty pictures of four mebibytes are past the budget, so the first went");

        void Show(int picture)
        {
            PhotonRealizer.Realize(new Image($"photo-{picture}", 100, 100), Width, Height, PhotonTheme.Instance, TestSettings.Light,
                new DisplayListBuilder(), imageLoader: photographs, imageCache: cache);
            cache.EndFrame();
        }
    }

    /// <summary>A screen that shows more than the budget keeps all of it, and lets it go once it is left, whether or not
    /// anything new is decoded there.</summary>
    [Fact]
    public void APictureOnTheScreen_IsKept_WhateverTheBudget()
    {
        const int shown = 40;
        var photographs = new Photographs();
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < shown; i++) page.Add(new Image($"thumbnail-{i}", 20, Height / shown));
        page.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 2 * Height }));
        var host = Open(new ScrollView(page) { Height = SizeValue.Fill }, photographs);

        Drawn(host).Should().Be(shown);
        host.Images.Bytes.Should().BeGreaterThan(DecodedImageCache.BudgetBytes, "the screen shows more than the budget");
        for (var frame = 1; frame < 5; frame++) Drawn(host, frame * 16).Should().Be(shown);
        photographs.Read.Should().Be(shown, "none of them was let go while it was shown");

        host.ScrollBy(Width / 2, Height / 2, 0, 2 * Height);
        Drawn(host, 100).Should().Be(0);
        host.Images.Bytes.Should().BeLessThanOrEqualTo(DecodedImageCache.BudgetBytes, "nobody sees them any more");
    }

    /// <summary>A picture that comes in at the top is painted before the ones already shown, which are then the oldest of
    /// the cache: none of them is let go for it.</summary>
    [Fact]
    public void APictureThatArrivesFirst_TakesNoneOfTheOnesTheSameFrameDraws()
    {
        const int shown = 30;
        var photographs = new Photographs();
        var host = Open(Feed(shown + 10, height: Height / shown), photographs);
        Drawn(host);
        host.ScrollBy(Width / 2, Height / 2, 0, 10 * Height / shown);
        Drawn(host, 16).Should().Be(shown);
        host.Images.Bytes.Should().BeGreaterThan(DecodedImageCache.BudgetBytes);
        var read = photographs.Read;

        host.ScrollBy(Width / 2, Height / 2, 0, -Height / shown);
        Drawn(host, 32).Should().Be(shown);

        photographs.Read.Should().Be(read + 1, "one picture came in, and one was decoded");
    }

    /// <summary>A source that cannot be read is not tried again while it is shown, and is bounded by their number, since
    /// it weighs next to nothing.</summary>
    [Fact]
    public void ASourceThatCannotBeRead_IsRemembered()
    {
        var photographs = new Photographs();
        var host = Open(Feed(DecodedImageCache.MaxEntries + 200, "lost", height: 60), photographs);

        for (var frame = 0; frame < 5; frame++) Drawn(host, frame * 16);
        photographs.Read.Should().Be(10, "ten are in the window, each asked for once");

        for (var frame = 5; frame < 200; frame++)
        {
            host.ScrollBy(Width / 2, Height / 2, 0, Height);
            Drawn(host, frame * 16);
        }
        photographs.Read.Should().BeGreaterThan(DecodedImageCache.MaxEntries);
        host.Images.Count.Should().BeLessThanOrEqualTo(DecodedImageCache.MaxEntries);
    }

    /// <summary>A <c>data:</c> address is the file itself, and what is kept counts it.</summary>
    [Fact]
    public void TheTextOfTheSource_IsCounted()
    {
        var address = "data:" + new string('a', 1_000_000);
        var host = Open(new Image(address, 100, 100), new Photographs());

        Drawn(host);

        host.Images.Bytes.Should().Be(PictureBytes + 2 * address.Length);
    }

    /// <summary>What a scroll view inside the window cuts away is out of sight too.</summary>
    [Fact]
    public void WhatAnInnerClipHides_IsNotDecoded()
    {
        var strip = new Row(gap: 0);
        for (var i = 0; i < 10; i++) strip.Add(new Image($"strip-{i}", 50, 50));
        var page = new Column(gap: 0) { Cross = CrossAlign.Start };
        page.Add(new Box(new BoxStyle { Width = 100, Height = 50 }, new ScrollView(strip, ScrollAxis.Horizontal)));
        var photographs = new Photographs();

        Drawn(Open(page, photographs)).Should().Be(2);

        photographs.Reads.Keys.Should().BeEquivalentTo("strip-0", "strip-1");
    }

    /// <summary>Under a pattern's box as under an image's.</summary>
    [Fact]
    public void APatternPastTheWindow_IsNotDecoded()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Width = 100, Height = Height, Background = new ImagePattern("linen", 50) }));
        page.Add(new Box(new BoxStyle { Width = 100, Height = 100, Background = new ImagePattern("below", 50) }));
        var photographs = new Photographs();

        Drawn(Open(new ScrollView(page) { Height = SizeValue.Fill }, photographs));

        photographs.Reads.Keys.Should().Equal("linen");
    }

    /// <summary>A pattern draws a tile made of its picture, and asks for the picture at every frame to know its proportions. So the
    /// picture is kept as long as the pattern is on the screen, and so is the tile: a page whose tiles are more than their own
    /// budget holds neither decodes nor composites in a frame that shows nothing new.</summary>
    [Fact]
    public void AFeedOfPatternsLongerThanBothBudgets_DecodesAndTilesEachOnce_WhileItIsShown()
    {
        const int feed = 40, scale = 3;
        (feed * 4L * (int)Width * scale * (int)Row * scale).Should().BeGreaterThan(PatternTileCache.BudgetBytes);
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < feed; i++)
            page.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = Row, Background = new ImagePattern($"cover-{i}", Width) }));
        var photographs = new Photographs();
        var host = Open(new ScrollView(page) { Height = SizeValue.Fill }, photographs);
        host.RenderScale = scale;

        var first = Textures(host, 0, DrawCommandKind.TiledTexture);
        first.Should().HaveCount(3, "three rows of 200 fill a window of 600");
        photographs.Read.Should().Be(3, "what the window does not show is not decoded");

        float time = 0;
        foreach (var step in new[] { Height, -Height })
        {
            for (var moved = 0f; moved < feed * Row; moved += Height)
            {
                host.ScrollBy(Width / 2, Height / 2, 0, step);
                var tiles = Textures(host, time += 16, DrawCommandKind.TiledTexture);
                var read = photographs.Read;
                Textures(host, time += 16, DrawCommandKind.TiledTexture).Should().Equal(tiles, "the same tiles are drawn again");
                photographs.Read.Should().Be(read, "a frame that shows nothing new decodes nothing");
            }
        }

        photographs.Reads.Should().HaveCount(feed, "every pattern was shown on the way");
        photographs.Reads["cover-0"].Should().Be(2, "its picture was let go on the way down, and read once more at the top");
    }

    /// <summary>A blur spreads what stands past the window's edge into the window, so what it blurs is drawn as far as it
    /// spreads: three deviations.</summary>
    [Theory]
    [InlineData(20, true)]    // the picture begins 40 below the window, within 60
    [InlineData(10, false)]   // and past 30
    public void WhatABlurSpreadsIntoTheWindow_IsDrawn(float blur, bool seen)
    {
        var page = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Positioned(new Box(new BoxStyle { Width = 100, Height = 100, Blur = blur },
            new Image("glow", 100, 100)), top: Height + 40, start: 0));

        Drawn(Open(page, new Photographs())).Should().Be(seen ? 1 : 0);
    }

    /// <summary>What lies under a phone's keyboard is drawn there: the window shows it again as the keyboard goes.</summary>
    [Fact]
    public void WhatTheKeyboardCovers_IsStillDrawn()
    {
        var page = new Stack { Width = SizeValue.Fill };
        page.Add(new Positioned(new Image("under", 100, 100), top: Height - 150, start: 0));
        var host = Open(page, new Photographs());

        Drawn(host).Should().Be(1);
        host.ViewInsets = new EdgeInsets(0, 0, 0, 200);
        Drawn(host, 16).Should().Be(1);
    }

    /// <summary>The copy of a carried card is drawn whole, what its list or the window's edge hides included, since the
    /// pointer takes it out of there.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheCopyOfACarriedCard_HoldsThePicturesHiddenInItsPlace(bool byItsList)
    {
        var card = new Column(gap: 0);
        card.Add(new Image("shown", 100, 100));
        card.Add(new Image("hidden", 100, 100));
        VisualNode list = new Sortable(new Column(gap: 0) { new SortableItem(card, "card") }, "list", _ => { });
        if (byItsList) list = new Box(new BoxStyle { Width = 100, Height = 100 }, new ScrollView(list));
        var top = byItsList ? 0 : Height - 100;
        var page = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Positioned(list, top: top, start: 0));
        var photographs = new Photographs();
        var host = Open(page, photographs);
        Drawn(host);
        photographs.Reads.Keys.Should().Equal("shown");

        host.PressDown(50, top + 50);
        host.PointerMove(80, top + 20);
        Drawn(host, 16);

        photographs.Reads.Keys.Should().BeEquivalentTo("shown", "hidden");
    }

    /// <summary>What stands in for a Hero in flight is drawn in the Hero's place, once everything else is: inside the
    /// blurred box that held the Hero, whose blur brings into the window what stands a little past its edge.</summary>
    [Fact]
    public void WhatIsDrawnAgainInABlurredBox_IsShownAsFarAsTheBlurSpreadsIt()
    {
        var (window, above) = (new Rect(0, 0, Width, Height), new Rect(0, -20, 100, 10));
        var builder = new DisplayListBuilder();
        builder.PushLayer(1, blur: 10);
        var place = builder.Place;
        builder.PopLayer();
        var shown = false;

        builder.DrawAgain(place, place.Index, again => shown = again.Reaches(above, window));

        shown.Should().BeTrue();
        builder.Reaches(above, window).Should().BeFalse("nothing blurs it here");
    }

    /// <summary>What leaves is drawn from what it recorded, and draws its own pictures: a picture of the page that went
    /// out of sight in the same moment moves every texture of the frame by one.</summary>
    [Fact]
    public void ALayerThatFadesOut_DrawsItsOwnPictures_WhenThePageDrawsFewer()
    {
        var page = new Leaving();
        var host = Open(page, new Photographs());
        var shown = Textures(host, 1000);
        shown.Should().HaveCount(3, "two pictures of the page, and the one that will leave");

        page.Leave();
        Textures(host, 2000);
        var fading = Textures(host, 2050);

        fading.Should().Equal(shown[1], shown[2]);
    }

    /// <summary>The texture each command of <paramref name="kind"/> draws in the frame, in order.</summary>
    private static List<TextureData> Textures(PhotonHost host, float timeMs, DrawCommandKind kind = DrawCommandKind.Texture)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        var frame = builder.Build();
        return [.. frame.Commands.ToArray().Where(command => command.Kind == kind)
            .Select(command => frame.Textures[command.TextureId])];
    }

    /// <summary>Two pictures, and a third in a layer. Left, the first and the layer go.</summary>
    private sealed class Leaving : StatefulComponent
    {
        private bool _left;

        public void Leave() => SetState(() => _left = true);

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Column(gap: 0);
            if (!_left) page.Add(new Image("first", 50, 50) { Key = "first" });
            page.Add(new Image("second", 50, 50) { Key = "second" });
            if (!_left) page.Add(new Presence(new Image("leaving", 50, 50)) { Key = "layer" });
            return page;
        }
    }
}
