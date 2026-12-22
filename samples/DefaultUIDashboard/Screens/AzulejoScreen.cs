using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// Cura's azulejo (#1938): a tiled field behind a surface, faded along a gradient and reaching past the surface's
/// edges, written in C# alone (<see cref="Azulejo"/>). The hero's field sits behind a profile card, and the three
/// slabs carry the same tile in white, each cut by its rounded surface.
/// <para>
/// The last section holds the scenes the targets are compared with, each at its own size and on its own ground:
/// <c>fade-probe</c>, a white box under every kind of mask over black, <c>azulejo-hero</c>, the hero's field over
/// Cura's cream, and the three slabs on the cream (<c>azulejo-quote</c>, <c>azulejo-pre-registration</c>,
/// <c>azulejo-get-started</c>). <c>scripts/check-cross-target-goldens.cs</c> opens this page in a browser, photographs
/// each by its id and compares it with the PNG the Reference backend drew from the same <see cref="Azulejo"/>.
/// </para>
/// <para>
/// A section holds a mask, a second one and a pattern in a component's state (<see cref="KeptMask"/>), which the
/// browser rebuilds from the hydration payload, and a press under the mask's zero, which still reaches its target.
/// </para>
/// <para>
/// A link on the desk leads here. The colours are Cura's, so they stay as they are in light and in dark.
/// </para>
/// </summary>
[Page("/azulejo", Title = "Azulejo — eQuantic Console")]
public sealed class AzulejoScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        return Column(gap: Space.S6, cross: CrossAlign.Start, children: [
            Text("The azulejo", TypeRole.Heading, theme.TextPrimary),
            Text("A tile repeated behind a surface, faded along a gradient and reaching past the surface's edges: "
                + "Cura's landing page, in C# alone.", TypeRole.BodyM, theme.TextSecondary),
            Section(theme, "The hero",
                "The field is the stack's first child: 64 dp above the profile, 80 dp past its end, faded by an ellipse "
                + "centred at 70% across and 35% down.",
                Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    MaxWidth = 640,
                    Padding = new EdgeInsets(24, 88, 104, 40),
                    Background = new ColorToken(Azulejo.Cream),
                    CornerRadius = new CornerRadii(Radius.Md),
                }, Azulejo.Hero(Profile()))),
            Section(theme, "The slabs",
                "The same tile in white, faint, fading out from one corner, each surface clipping what reaches past it.",
                Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640 }, Column(gap: Space.S5, children: [
                    Azulejo.QuoteSlab(SlabText("“They chose me for the week I had, not the week they needed.”", 38)),
                    Azulejo.PreRegistrationSlab(SlabText("Pre-register as a caregiver: it takes five minutes.", 40)),
                    Azulejo.GetStartedSlab(SlabText("Be among the first in Porto.", 48)),
                ]))),
            Section(theme, "Held in a page's state",
                "The server sets two masks and a pattern before the page exists, and the browser rebuilds each as the "
                + "kind it is, on a reload and on a navigation. The right half of the pressable is hidden, and still takes "
                + "the press.",
                KeptMask()),
            Section(theme, "The scenes both targets are compared with",
                "fade-probe: a white box under each mask, over black, so the browser's red channel is the mask. "
                + "azulejo-hero: the hero's field over the cream. And each slab on the cream, its faint white over "
                + "the dark ground blended as both targets blend it (#1953).",
                Column(gap: Space.S5, cross: CrossAlign.Start, children: [
                    new Box(new BoxStyle { Background = new ColorToken(Color.Black) }, Azulejo.FadeProbe())
                    {
                        Bookmark = "fade-probe",
                    },
                    new Box(new BoxStyle(), Azulejo.HeroScene()) { Bookmark = "azulejo-hero" },
                    new Box(new BoxStyle(), Azulejo.QuoteScene()) { Bookmark = "azulejo-quote" },
                    new Box(new BoxStyle(), Azulejo.PreRegistrationScene()) { Bookmark = "azulejo-pre-registration" },
                    new Box(new BoxStyle(), Azulejo.GetStartedScene()) { Bookmark = "azulejo-get-started" },
                ])),
        ]);
    }

    private static VisualNode Section(IAppTheme theme, string title, string note, VisualNode content) =>
        Column(gap: Space.S2, cross: CrossAlign.Start, children: [
            Text(title, TypeRole.Title, theme.TextPrimary),
            Text(note, TypeRole.Caption, theme.TextSecondary),
            content,
        ]);

    /// <summary>A profile as a family would see it: who, what they do, and when they are free.</summary>
    private static VisualNode Profile() =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = new EdgeInsets(28, 28, 28, 28),
            CornerRadius = new CornerRadii(22),
            Background = new ColorToken(Color.White),
            BorderColor = new ColorToken(Color.FromRgba(0x3E, 0x27, 0x23, 26)),
            BorderWidth = 1,
        }, Column(gap: 14, children: [
            Row(gap: 16, cross: CrossAlign.Center, children: [
                Box(new BoxStyle
                {
                    Width = 64,
                    Height = 64,
                    CornerRadius = new CornerRadii(16),
                    Background = new ColorToken(Azulejo.Forest),
                }),
                Column(gap: 4, children: [
                    Text("Luana Ferreira", TypeRole.Title, new ColorToken(Azulejo.Bark)),
                    Text("Home care, mobility and dementia support, eight years.", TypeRole.BodyM,
                        new ColorToken(Color.FromRgb(0x6D, 0x5D, 0x57))),
                ]),
            ]),
            Text("Free on weekday mornings in Porto.", TypeRole.BodyM, new ColorToken(Azulejo.Bark)),
        ]));

    /// <summary>A slab's words, white, inside the padding Cura's section gives them.</summary>
    private static VisualNode SlabText(string text, float padding) =>
        Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(padding) },
            Text(text, TypeRole.Title, new ColorToken(Color.White)));
}
