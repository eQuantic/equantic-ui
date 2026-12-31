using FluentAssertions;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An icon that answers its button's states apart from the label (#2602), as Fluent 2's subtle button does
/// (<c>useButtonStyles.styles.ts</c>, <c>webLightTheme</c>): the label is #424242 and #242424 under the pointer and the
/// press, the icon keeps the label's ink at rest and takes the brand's #0f6cbd hovered and #115ea3 pressed, over a fill of
/// none, #f5f5f5 and #e0e0e0. Stated in a theme's <see cref="ButtonTheme.Icon"/> and drawn on both targets.
/// </summary>
public class FluentSubtleButtonGoldenTests
{
    private static ColorToken Ink(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    private static readonly ColorToken Rest = Ink(0x42, 0x42, 0x42), Strong = Ink(0x24, 0x24, 0x24);
    private static readonly ColorToken Hovered = Ink(0x0f, 0x6c, 0xbd), Pressed = Ink(0x11, 0x5e, 0xa3);

    private static readonly IAppTheme Fluent = PhotonTheme.Instance.With(button: new ButtonTheme
    {
        Container = new VariantStyles
        {
            Ghost = new PartStyle
            {
                Foreground = Rest,
                Hover = new PartDiff { Background = Ink(0xf5, 0xf5, 0xf5), Foreground = Strong },
                Pressed = new PartDiff { Background = Ink(0xe0, 0xe0, 0xe0), Foreground = Strong },
            },
        },
        Icon = new VariantStyles
        {
            Ghost = new PartStyle
            {
                Hover = new PartDiff { Foreground = Hovered },
                Pressed = new PartDiff { Foreground = Pressed },
            },
        },
    });

    private static ButtonSheet Sheet(ButtonLook look) => new(Fluent,
        [("Subtle", _ => new Button("Subtle", Variant.Ghost, leading: new Icon(new IconGlyph("square", "M4 4h16v16H4z"))))],
        look);

    private static bool Inked(DrawCommand command, Color ink) =>
        command.Kind != DrawCommandKind.Clear && (command.Paint.Color.R, command.Paint.Color.G, command.Paint.Color.B) == (ink.R, ink.G, ink.B);

    private static DrawCommand[] Frame(VisualNode cell)
    {
        var builder = new DisplayListBuilder();
        new PhotonHost(cell, Fluent, TestSettings.Light, 220, 60) { SmoothScroll = false }.RenderFrame(builder, 0);
        return builder.Build().Commands.ToArray();
    }

    [Theory]
    [InlineData(ButtonLook.Rest)]
    [InlineData(ButtonLook.Hovered)]
    [InlineData(ButtonLook.Pressed)]
    public void TheIcon_TakesItsOwnInk_InEveryState_OnBothTargets(ButtonLook look)
    {
        var (label, icon) = look switch
        {
            ButtonLook.Hovered => (Strong, Hovered),
            ButtonLook.Pressed => (Strong, Pressed),
            _ => (Rest, Rest),
        };
        var name = $"fluent-subtle-button-{look.ToString().ToLowerInvariant()}";

        var web = Sheet(look);
        GoldenImage.MatchText(web.Web(), $"{name}-web");
        var css = web.WebCss(0);
        css.Should().Contain(TokenCss.ValueAt(label, ContrastLevel.Standard), $"{look}: the label's ink");
        css.Should().Contain(TokenCss.ValueAt(icon, ContrastLevel.Standard), $"{look}: the icon's ink");

        var photon = Sheet(look).Photon();
        GoldenImage.Match(photon.Width, photon.Height, photon.Pixels, name);

        // The reference backend draws a placeholder for a glyph and for a line of text, faded, so the inks are read
        // from the display list: the colour each is painted with.
        var frame = Frame(web.Cell(0));
        var drawnLabel = label.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var drawnIcon = icon.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        frame.Count(command => Inked(command, drawnIcon)).Should().Be(look == ButtonLook.Rest ? 2 : 1,
            $"{look}: the glyph is painted in the icon's ink, {drawnIcon}, which at rest is the label's too");
        frame.Count(command => Inked(command, drawnLabel)).Should().Be(look == ButtonLook.Rest ? 2 : 1,
            $"{look}: the label is painted in its own ink, {drawnLabel}");
    }
}
