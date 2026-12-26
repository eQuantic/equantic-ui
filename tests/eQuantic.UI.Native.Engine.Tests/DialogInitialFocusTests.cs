using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="Dialog"/> opened from the keyboard puts the focus on its safe action, the <c>Ghost</c> one, which it wraps
/// in a <see cref="Focus"/> with <c>autofocus</c>, so Enter pressed on reflex cancels instead of committing (#2099). The
/// web lands it there; these cases drive the real component through <see cref="PhotonHost"/>, the keyboard's own path.
/// </summary>
public class DialogInitialFocusTests
{
    private static PhotonHost Host(VisualNode root) =>
        new(root, PhotonTheme.Instance, TestSettings.Light, 800, 600)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };

    private static void Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
    }

    /// <summary>A page whose one button asks to delete a card, and the dialog it opens: Keep, the safe action, and
    /// Delete, the safe one first or last. Last, the dialog's first stop is Delete, so only the autofocus sends the
    /// focus to Keep.</summary>
    private sealed class Page(bool safeFirst) : StatefulComponent
    {
        private bool _asking;

        public string Answer { get; private set; } = "";

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Stack();
            page.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(24) }),
                () => SetState(() => _asking = true),
                label: "Delete card"));
            if (_asking)
            {
                var keep = new DialogAction(new Text("Keep"), () => SetState(() => { Answer = "kept"; _asking = false; }),
                    Variant.Ghost);
                var delete = new DialogAction(new Text("Delete"),
                    () => SetState(() => { Answer = "deleted"; _asking = false; }), Variant.Destructive);
                page.Add(new Dialog(new Text("Delete the card?"), new Text("It goes for good."),
                    safeFirst ? [keep, delete] : [delete, keep]));
            }
            return page;
        }
    }

    /// <summary>The page, its button reached with Tab and pressed with Enter, both through the host's key path.</summary>
    private static (PhotonHost Host, Page Page) Opened(bool safeFirst)
    {
        var page = new Page(safeFirst);
        var host = Host(page);
        Settle(host);
        host.KeyDown("Tab").Should().BeTrue();
        Settle(host);
        (host.Focused?.Label).Should().Be("Delete card", "the keyboard is on the button that opens the dialog");
        host.KeyDown("Enter").Should().BeTrue();
        Settle(host);
        return (host, page);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADialogOpenedFromTheKeyboard_FocusesItsSafeAction(bool safeFirst)
    {
        var (host, _) = Opened(safeFirst);

        host.Focused.Should().NotBeNull("the dialog takes the focus as it opens");
        // A button is a box around the row its child is drawn in.
        host.Focused!.Child.Should().BeOfType<Box>().Which.Child.Should().BeOfType<Row>().Which.Children.OfType<Text>()
            .Select(text => text.PlainContent).Should().Equal(["Keep"], "the focus lands on the dialog's safe action, its Ghost one");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Enter_PressedOnReflexInTheDialog_Keeps(bool safeFirst)
    {
        var (host, page) = Opened(safeFirst);

        // Through the host's key path, so a key a layer binds would be met before the focused action is.
        host.KeyDown("Enter").Should().BeTrue();
        Settle(host);

        page.Answer.Should().Be("kept", "Enter on the action the dialog focused cancels instead of committing");
    }
}
