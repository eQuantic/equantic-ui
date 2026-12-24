using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using Xunit;
using static eQuantic.UI.Components.UI;

namespace eQuantic.UI.Native.Testing.Tests;

/// <summary>
/// Every scenario of the <c>component-testing</c> spec's Photon requirements, through the package's
/// public surface alone, as an app's test project reaches it.
/// </summary>
public class PhotonTesterTests
{
    private const string Sentence = "The quick brown fox jumps over the lazy dog near the quiet river bank";

    [Fact]
    public void ATextsLines_AreTheOnesItsWidthAllows()
    {
        foreach (var (width, wraps) in new[] { (1280f, false), (160f, true) })
        {
            using var tester = new PhotonTester(width: width, height: 600);
            tester.Pump(Column(children: [Text(Sentence)]));

            var sentence = tester.Find(Sentence);
            Assert.NotNull(sentence.Text);
            if (wraps) Assert.True(sentence.Text!.Lines.Count > 1, $"At {width} dp the sentence measured {sentence}.");
            else Assert.Single(sentence.Text!.Lines);
            Assert.True(sentence.Bounds.X >= 0 && sentence.Bounds.Right <= width, $"{sentence} leaves a {width} dp viewport.");
        }
    }

    [Fact]
    public void TheDensityATestNames_IsTheOneTheControlsAreLaidOutAt()
    {
        float HeightAt(Density density)
        {
            using var tester = new PhotonTester(width: 400, height: 300, density: density);
            tester.Pump(Column(children: [Button("Save", onPressed: () => { })]));
            return tester.Find(SemanticRole.Button, "Save").Bounds.Height;
        }

        Assert.True(HeightAt(Density.Compact) < HeightAt(Density.Comfortable),
            $"Compact {HeightAt(Density.Compact)} dp, Comfortable {HeightAt(Density.Comfortable)} dp.");
    }

    public sealed class Counter : StatefulComponent
    {
        private int _count = 1;

        public void Set(int count) => SetState(() => _count = count);

        public override VisualNode Build(ComponentContext context) => Column(children: [Text($"Count: {_count}")]);
    }

    [Fact]
    public void AMeasurementHeldAcrossAFrame_KeepsWhatItMeasured()
    {
        using var tester = new PhotonTester(width: 400, height: 300);
        var counter = new Counter();
        tester.Pump(counter);
        var before = tester.Find("Count: 1");
        var firstRoot = tester.Root;
        var (firstBox, firstLine) = (before.Bounds, before.Text!.Lines[0].Width);

        counter.Set(1_000_000);
        Assert.True(tester.HasScheduledFrame);
        tester.Pump();

        // A text in a column takes the column's width, so the box holds still: the LINE is what grew.
        var after = tester.Find("Count: 1000000");
        Assert.True(after.Text!.Lines[0].Width > firstLine, $"Before {before}, after {after}.");
        Assert.Equal("Count: 1000000", Texts(tester.Root).Single());
        Assert.False(tester.HasScheduledFrame);

        // A host that recycles frames hands the first frame's nodes to the frame after the next, which
        // writes over them: the measurement held from the first frame must not move with it.
        counter.Set(42);
        tester.Pump();

        Assert.Equal("Count: 42", Texts(tester.Root).Single());
        Assert.Equal(firstBox, before.Bounds);
        Assert.Equal(firstLine, before.Text!.Lines[0].Width);
        Assert.Equal("Count: 1", Texts(firstRoot).Single());
    }

    [Fact]
    public void AButton_IsFoundByItsLabel()
    {
        using var tester = new PhotonTester(width: 400, height: 300);
        tester.Pump(Card(Column(gap: Space.S2, children:
        [
            Text("Ana"),
            Button("Sign up", onPressed: () => { }),
        ])));

        var button = tester.Find("Sign up");
        var card = tester.Root.Bounds;
        Assert.True(button.Bounds.Width > 0 && button.Bounds.Height > 0, button.ToString());
        Assert.True(button.Bounds.X >= card.X && button.Bounds.Right <= card.Right
                    && button.Bounds.Y >= card.Y && button.Bounds.Bottom <= card.Bottom,
            $"{button} lies outside the card at {card}.");
    }

    [Fact]
    public void ANameNothingAnnounces_FailsWithWhatIsAnnounced()
    {
        using var tester = new PhotonTester(width: 400, height: 300);
        tester.Pump(Column(children: [Text("Ana"), Button("Sign up", onPressed: () => { })]));

        var failure = Assert.Throws<InvalidOperationException>(() => tester.Find("Log out"));
        Assert.Contains("\"Log out\"", failure.Message);
        Assert.Contains("\"Sign up\"", failure.Message);
        Assert.Contains("\"Ana\"", failure.Message);
    }

    [Fact]
    public void ANameTwoNodesAnnounce_FailsAndAsksForTheRole_WhichTellsThemApart()
    {
        using var tester = new PhotonTester(width: 400, height: 300);
        tester.Pump(Column(children: [Text("Save"), Button("Save", onPressed: () => { })]));

        var failure = Assert.Throws<InvalidOperationException>(() => tester.Find("Save"));
        Assert.Contains("name the role", failure.Message);
        Assert.IsAssignableFrom<VisualNode>(tester.Find(SemanticRole.Button, "Save").Node);
        Assert.NotNull(tester.Find(SemanticRole.StaticText, "Save").Text);
    }

    public sealed class Price : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Column(children: [Text(1234.5.ToString("N1"))]);
    }

    [Fact]
    public void TheCultureATestNames_IsTheOneAComponentFormatsWith()
    {
        var before = CultureInfo.CurrentCulture;
        using var tester = new PhotonTester(culture: new CultureInfo("pt-BR"), width: 400, height: 300);
        tester.Pump(new Price());

        Assert.NotNull(tester.Find("1.234,5").Text);
        Assert.Equal(before, CultureInfo.CurrentCulture);
    }

    [Fact]
    public void AnOpenDialog_IsLaidOutAsALayer_AndItsTextIsFoundThere()
    {
        using var tester = new PhotonTester(width: 600, height: 400);
        tester.Pump(Column(children:
        [
            Text("Behind"),
            Dialog("Delete file", "This cannot be undone.", [new DialogAction("Delete")]),
        ]));

        var layer = Assert.Single(tester.Layers);
        var body = tester.Find("This cannot be undone.");
        Assert.Contains(body, Descendants(layer));
        Assert.DoesNotContain(body, Descendants(tester.Root));
    }

    public sealed class Lifecycle : StatefulComponent
    {
        public int Unmounted { get; private set; }

        protected override void OnUnmount() => Unmounted++;

        public override VisualNode Build(ComponentContext context) => Text("Alive");
    }

    [Fact]
    public void DisposingTheTester_TakesTheTreeDown()
    {
        var component = new Lifecycle();
        var tester = new PhotonTester(width: 400, height: 300);
        tester.Pump(component);
        Assert.Equal(0, component.Unmounted);

        tester.Dispose();

        Assert.Equal(1, component.Unmounted);
        Assert.Throws<ObjectDisposedException>(() => tester.Find("Alive"));
    }

    [Fact]
    public void ATesterOnASecondThread_IsRefused_WhileAnotherIsMounted()
    {
        var first = new PhotonTester(width: 400, height: 300);
        first.Pump(Text("First"));

        var failure = OnAnotherThread(() =>
        {
            using var second = new PhotonTester(width: 400, height: 300);
            second.Pump(Text("Second"));
        });
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Contains("one UI thread a process", failure!.Message);

        first.Dispose();
        Assert.Null(OnAnotherThread(() =>
        {
            using var second = new PhotonTester(width: 400, height: 300);
            second.Pump(Text("Second"));
            Assert.NotNull(second.Find("Second").Text);
        }));
    }

    /// <summary>Runs <paramref name="action"/> on a thread of its own and answers what it threw.</summary>
    private static Exception? OnAnotherThread(Action action)
    {
        Exception? thrown = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { thrown = exception; }
        });
        thread.Start();
        thread.Join();
        return thrown;
    }

    [Fact]
    public void TwoTestersOnOneThread_MeasureSideBySide()
    {
        using var comfortable = new PhotonTester(width: 400, height: 300);
        using var compact = new PhotonTester(width: 400, height: 300, density: Density.Compact);
        comfortable.Pump(Column(children: [Button("Save", onPressed: () => { })]));
        compact.Pump(Column(children: [Button("Save", onPressed: () => { })]));

        Assert.True(compact.Find(SemanticRole.Button, "Save").Bounds.Height
                    < comfortable.Find(SemanticRole.Button, "Save").Bounds.Height);
    }

    [Fact]
    public void ThePackage_IsMarkedAsTheNativeTrackIs()
    {
        var mark = typeof(PhotonTester).Assembly.GetCustomAttribute<ExperimentalAttribute>();
        Assert.NotNull(mark);
        Assert.Equal("EQX0001", mark!.DiagnosticId);
    }

    [Fact]
    public void ThePixels_AreTheViewportsSize_AndCarryTheThemesBackground()
    {
        using var tester = new PhotonTester(width: 40, height: 30);
        tester.Pump(Column(children: [Text("Hi")]));

        var pixels = tester.ReadPixelsSrgb();
        Assert.Equal(40 * 30 * 4, pixels.Length);
        // The corner far from the text is the page's background, opaque.
        Assert.Equal(255, pixels[^1]);
    }

    private static IEnumerable<MeasuredNode> Descendants(MeasuredNode node) =>
        new[] { node }.Concat(node.Children.SelectMany(Descendants));

    private static IEnumerable<string> Texts(MeasuredNode node) =>
        Descendants(node).Where(each => each.Text is not null && each.Node is Text).Select(each => ((Text)each.Node).Content);

    private static MeasuredNode Find(MeasuredNode root, string content) =>
        Descendants(root).Single(each => each.Node is Text text && text.Content == content);

    private sealed class Throws : UiComponent
    {
        public override VisualNode Build(ComponentContext context) => throw new InvalidOperationException("no data");
    }

    /// <summary>What a screen contained is the tester's to read (#1452), so a test can say it drew whole.</summary>
    [Fact]
    public void WhatAScreenContained_IsNamedInTheTestersBoundary()
    {
        using var tester = new PhotonTester();
        var column = new Column(gap: 0);
        column.Add(new Throws());

        tester.Pump(column);

        Assert.Equal(["Throws"], tester.Boundary.Contained);
    }

    /// <summary>A second tree starts over, its tally included: what the first one contained is not read as
    /// the second one's.</summary>
    [Fact]
    public void ASecondTree_StartsWithNothingContained()
    {
        using var tester = new PhotonTester();
        var broken = new Column(gap: 0);
        broken.Add(new Throws());
        tester.Pump(broken);

        tester.Pump(new Column(gap: 0));

        Assert.Empty(tester.Boundary.Contained);
    }

    /// <summary>A button that toggles, a filter chip, and one that toggles nothing.</summary>
    public sealed class Filters : StatefulComponent
    {
        private bool _income = true;

        public void Toggle() => SetState(() => _income = !_income);

        public override VisualNode Build(ComponentContext context) => Row(children:
        [
            Pressable(Text("Income"), Toggle, selected: _income),
            Button("Apply", onPressed: () => { }),
        ]);
    }

    [Fact]
    public void AButtonThatToggles_SaysWhetherItIsSelected_AndOneThatTogglesNothingSaysNeither()
    {
        using var tester = new PhotonTester(width: 400, height: 300);
        var filters = new Filters();
        tester.Pump(filters);
        bool? Said(string name) => Assert.Single(tester.Semantics, stop => stop.Label == name).Selected;

        Assert.True(Said("Income"));
        Assert.Null(Said("Apply"));

        filters.Toggle();
        tester.Pump();

        Assert.False(Said("Income"));
        Assert.Null(Said("Apply"));
    }

    [Fact]
    public void WhatAFrameAnnounces_IsReadOnlyOnceOneWasDrawn()
    {
        using var tester = new PhotonTester(width: 400, height: 300);

        Assert.Throws<InvalidOperationException>(() => tester.Semantics);
    }

    /// <summary>Shows one node under less motion and another without (#499).</summary>
    public sealed class Settling : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            Column(children: [Text(context.ReducedMotion ? "Resting" : "Moving")]);
    }

    [Fact]
    public void TheMotionSettingATestNames_IsTheOneAComponentReads()
    {
        using (var still = new PhotonTester(width: 400, height: 300, reducedMotion: true))
        {
            still.Pump(new Settling());
            Assert.True(still.ReducedMotion);
            Assert.Equal("Resting", Texts(still.Root).Single());
        }

        using var moving = new PhotonTester(width: 400, height: 300);
        moving.Pump(new Settling());
        Assert.False(moving.ReducedMotion);
        Assert.Equal("Moving", Texts(moving.Root).Single());
    }

    [Theory]
    [InlineData(ContrastLevel.Standard)]
    [InlineData(ContrastLevel.Medium)]
    [InlineData(ContrastLevel.More)]
    public void TheContrastATestNames_IsTheOneTheFramePaintsAt(ContrastLevel contrast)
    {
        var primary = PhotonTheme.Instance.Colors(Variant.Primary).Base;
        // The theme steps Primary up at More in its dark leg (the handoff's), so the frame is painted dark.
        Assert.NotEqual(primary.Dark, primary.MoreDark);
        using var tester = new PhotonTester(width: 100, height: 100, mode: ThemeMode.Dark, contrast: contrast);
        tester.Pump(Column(children: [Box(new BoxStyle { Width = 60, Height = 30, Background = primary })]));

        var pixels = tester.ReadPixelsSrgb();
        var at = (10 * 100 + 10) * 4;
        var painted = Color.FromRgb(pixels[at], pixels[at + 1], pixels[at + 2]);
        Assert.Equal(contrast, tester.Contrast);
        // The handoff defines two levels, so PhotonTheme answers at Medium what it answers at More (#2480).
        Assert.Equal(contrast switch
        {
            ContrastLevel.Standard => primary.Dark,
            ContrastLevel.Medium or ContrastLevel.More => primary.MoreDark,
            _ => throw new ArgumentOutOfRangeException(nameof(contrast), contrast, "a level this test names no leg for"),
        }, painted);
    }
}
