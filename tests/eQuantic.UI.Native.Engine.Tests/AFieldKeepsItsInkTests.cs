using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A component of the catalog that draws a field on a surface of its own draws the text in that surface's ink and in its
/// own type, wherever the app puts it (#3010). An entry takes both from the box it is in, so a field that stated neither
/// wrote white on white inside a dark hero whose text is white, and at the hero's size.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class AFieldKeepsItsInkTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public AFieldKeepsItsInkTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>Answers that a name can be changed, which is all the field that asks for the new one needs.</summary>
    private sealed class AnyName : ICodeRenameProvider
    {
        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult<CodeRenameTarget?>(null);

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation) => Task.FromResult<CodeRenameEdits?>(null);
    }

    /// <summary>A section no field of the catalog looks like: an ink and a line height of its own.</summary>
    private static readonly BoxStyle Hero = new()
    {
        Foreground = new ColorToken(Color.FromRgb(0xE0, 0x20, 0xC0)),
        Content = new ContentStyle { Type = new TypeStyle(40f, 60f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
    };

    private static PhotonHost Host(VisualNode field, bool inTheHero) =>
        new(new Box(inTheHero ? Hero : new BoxStyle(), field), PhotonTheme.Instance, TestSettings.Light, 480, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            SmoothScroll = false,
            // The editor's keys below are the Mac's, whatever machine runs the test.
            KeyboardConvention = KeyboardConvention.Apple,
        };

    /// <summary>What a frame writes in its entries: each text's ink and the height of its line.</summary>
    private static List<(Color Ink, float Line)> Written(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        var regions = host.RenderFrame(builder).TextRegions;
        regions.Should().NotBeEmpty("the component draws an entry");
        var written = builder.Build().Commands.ToArray()
            .Where(command => command.Glyphs && regions.Any(region => region.Bounds.Contains(command.Shape.Rect.Center)))
            .Select(command => (command.Paint.Color, command.Shape.Rect.Height)).ToList();
        written.Should().NotBeEmpty("the entry holds a text or shows a placeholder");
        return written;
    }

    private static void IsWrittenAlikeInTheHero(Func<VisualNode> field, Action<PhotonHost> open)
    {
        var alone = Host(field(), inTheHero: false);
        open(alone);
        var inside = Host(field(), inTheHero: true);
        open(inside);

        Written(inside).Should().Equal(Written(alone));
    }

    public static TheoryData<string> Fields => [.. ControlMatrix.Controls()
        .Where(control => control.Unbuilt is null && HoldsAnEntry(control)).Select(control => control.Name)];

    /// <summary>The control at the first cell it accepts: a field has no Small size, and says so by throwing. The matrix
    /// builds the number's and the money's fields empty, with nothing to write.</summary>
    private static VisualNode Built(Control control)
    {
        if (control.Name == "Components.NumberInput") return new NumberInput(7, null, "Days");
        if (control.Name == "Components.MoneyInput") return new MoneyInput(700, null, "Price", Currency.Euro);
        foreach (var cell in ControlMatrix.CellsOf(control))
        {
            try { return ControlMatrix.InTheCulture(() => ControlMatrix.Build(control, cell)); }
            catch (Exception refused) when (refused is ArgumentException || refused.InnerException is ArgumentException) { }
        }
        throw new InvalidOperationException($"{control.Name} accepts no cell");
    }

    private static bool HoldsAnEntry(Control control) =>
        Host(Built(control), inTheHero: false).RenderFrame(new DisplayListBuilder()).TextRegions.Count > 0;

    [Fact]
    public void TheCatalogHasFields() => Fields.Count.Should().BeGreaterThan(5);

    [Theory]
    [MemberData(nameof(Fields))]
    public void AFieldOfTheCatalog(string name) => IsWrittenAlikeInTheHero(
        () => Built(ControlMatrix.Controls().Single(control => control.Name == name)), _ => { });

    [Theory]
    [InlineData("f", KeyModifiers.Command)]
    [InlineData("f", KeyModifiers.Alt | KeyModifiers.Command)]
    [InlineData("g", KeyModifiers.Control)]
    [InlineData("F2", KeyModifiers.None)]
    public void AFieldTheCodeEditorOpens(string key, KeyModifiers modifiers) => IsWrittenAlikeInTheHero(
        () => new CodeEditor("searchable text", "csharp") { ShowLineNumbers = false, RenameProviders = [new AnyName()] }, host =>
        {
            host.RenderFrame(new DisplayListBuilder());
            var region = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single();
            var origin = region.Surface.Grid().Origin;
            var (x, y) = (region.Bounds.X + origin.X + 1, region.Bounds.Y + origin.Y + 2);
            host.PressDown(x, y);
            host.PressUp(x, y);
            host.KeyDown(key, modifiers);
            host.RenderFrame(new DisplayListBuilder());
            host.TextInput("7").Should().BeTrue();
        });

    [Fact]
    public void TheFieldOfANodeBeingRenamed() => IsWrittenAlikeInTheHero(
        () => new TreeView([new TreeNode("a", "App.cs"), new TreeNode("b", "Ui.cs")], label: "Files",
            onRenamed: (_, _) => Task.CompletedTask),
        host =>
        {
            host.RenderFrame(new DisplayListBuilder());
            foreach (var key in (string[])["Tab", "ArrowDown", "F2"])
            {
                host.KeyDown(key);
                host.RenderFrame(new DisplayListBuilder());
            }
            host.HasTextFocus.Should().BeTrue("F2 opens the field of the name");
        });
}
