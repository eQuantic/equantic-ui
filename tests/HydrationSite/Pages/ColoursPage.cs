using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose sections stand in other colours (#2310, #2311), the case a browser answers: a text that names no colour,
/// a field, its hint, the text a selection covers and the scrollbars are the section's, a section nested in it that goes
/// back to the page's theme is the page's, and a foreground a box states above a section wins, at rest or under the
/// pointer. A control that fills a box that clips has its focus ring inside (#2807), in the colours of the section it
/// stands in and not of one it holds. <c>tests/e2e/tests/colour-scope.spec.ts</c> reads what each label is painted in.
/// </summary>
[Page("/colours")]
public sealed class ColoursPage : StatelessComponent
{
    private static readonly SectionTheme Section = new();

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Text("Colours", TypeRole.Heading),
            Text("outside before", TypeRole.BodyM),
            new Theme(Section, Column(gap: Space.S2, children: [
                Text("inside", TypeRole.BodyM),
                new Theme(PhotonTheme.Instance, Column(children: [Text("back on the page", TypeRole.BodyM)])),
                Text("inside again", TypeRole.BodyM),
                TextEntry("", placeholder: "hint", label: "Section field"),
                new SectionCounter(),
                Cut(Text("rung in the section", TypeRole.BodyM)),
            ])),
            new Box(new BoxStyle { Foreground = PhotonTheme.Instance.LinkColor },
                new Theme(Section, Text("under a foreground", TypeRole.BodyM))),
            new Box(new BoxStyle { Hover = new StyleDiff { Foreground = PhotonTheme.Instance.LinkColor } },
                new Theme(Section, Text("under a hover", TypeRole.BodyM))),
            Cut(new Theme(Section, Text("rung on the page", TypeRole.BodyM))),
            Text("outside after", TypeRole.BodyM),
        ]);

    /// <summary>A control with no room around it: as large as the box that clips it.</summary>
    private static Box Cut(VisualNode content) =>
        new(new BoxStyle { Width = 200, Height = 40, Clip = true },
            Pressable(new Box(new BoxStyle { Width = 200, Height = 40 }, content), () => { }));
}
