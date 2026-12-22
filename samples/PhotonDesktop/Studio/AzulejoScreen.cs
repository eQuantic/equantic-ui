using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// Cura's azulejo (#1938) on Photon: the hero's field behind a profile card and the three slabs, from the same
/// <see cref="Azulejo"/> the web dashboard draws at <c>/azulejo</c>, and the scene <c>azulejo-hero</c> both targets
/// are compared with, first, at the window's top start corner.
/// <para>
/// The scene comes first so a capture of the window can be cut at a known place and compared with the golden: it
/// starts at the page's padding, 20 dp from the window's top and start edges.
/// </para>
/// </summary>
public sealed class AzulejoScreen : StatelessComponent
{
    /// <summary>Where the scene <c>azulejo-hero</c> starts in the window, in dp from its top start corner.</summary>
    public const float SceneInset = 20;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        // The web dashboard's layout frames this page; here it is the whole window, so it scrolls itself.
        return ScrollView(Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(SceneInset),
            Background = theme.Background,
        }, Column(gap: Space.S6, cross: CrossAlign.Start, children: [
            Azulejo.HeroScene(),
            Text("The azulejo", TypeRole.Heading, theme.TextPrimary),
            Text("A tile repeated behind a surface, faded along a gradient and reaching past the surface's edges: "
                + "Cura's landing page, in C# alone.", TypeRole.BodyM, theme.TextSecondary),
            Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                MaxWidth = 640,
                Padding = new EdgeInsets(24, 88, 104, 40),
                Background = new ColorToken(Azulejo.Cream),
                CornerRadius = new CornerRadii(Radius.Md),
            }, Azulejo.Hero(Profile())),
            Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640 }, Column(gap: Space.S5, children: [
                Azulejo.QuoteSlab(SlabText("“They chose me for the week I had, not the week they needed.”", 38)),
                Azulejo.PreRegistrationSlab(SlabText("Pre-register as a caregiver: it takes five minutes.", 40)),
                Azulejo.GetStartedSlab(SlabText("Be among the first in Porto.", 48)),
            ])),
        ])), height: SizeValue.Fill);
    }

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
