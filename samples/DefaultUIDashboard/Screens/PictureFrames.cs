using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The frames a picture takes its width from (#682), written once for both samples: a column capped at 540 with one
/// photograph at four by five and again at four by three, a card of a row that wraps, the photograph zoomed on a point and
/// a picture beside a taller neighbour in a row that stretches. The sources say their sizes, so the dashboard's come from
/// <c>Images</c> and the Studio's are stated in C#. <c>pictures.spec.ts</c> reads these boxes in the browsers, and
/// <c>ThePicturesScreenOnPhotonTests</c> holds Photon's to the same numbers.
/// </summary>
public sealed class PictureFrames(ImageSource portrait, ImageSource workshop) : StatelessComponent
{
    /// <summary>The width a column of one photograph stops growing at.</summary>
    private const float Frame = 540;

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var rounded = new CornerRadii(Radius.Lg);

        return Column(gap: Space.S5, width: SizeValue.Fill, children: [
            Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = Frame },
                Image(portrait, SizeValue.Fill, label: "A figure before two hills, cut to four by five",
                    aspectRatio: 4f / 5, cornerRadius: rounded)),
            Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = Frame },
                Image(portrait, SizeValue.Fill, label: "The same figure, cut to four by three",
                    aspectRatio: 4f / 3, cornerRadius: rounded)),
            Row(gap: Space.S4, cross: CrossAlign.Start, wrap: true, width: SizeValue.Fill, children: [
                Box(new BoxStyle { Width = 320 }, Card(Column(gap: Space.S3, children: [
                    Image(workshop, SizeValue.Fill, label: "The workshop's hills", aspectRatio: 4f / 3),
                    Text("A card of a row that wraps", TypeRole.Label, theme.TextPrimary),
                ]))),
                Box(new BoxStyle { Width = 320 }, Card(Text("The card beside it", TypeRole.Label, theme.TextPrimary))),
            ]),
            Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = Frame },
                Image(portrait, SizeValue.Fill, label: "The figure, closer", aspectRatio: 16f / 9,
                    focalPoint: new Point(0.38f, 0.45f), zoom: 1.6f, cornerRadius: rounded)),
            Row(gap: Space.S4, cross: CrossAlign.Stretch, width: SizeValue.Fill, children: [
                Image(workshop, SizeValue.Fill, label: "The workshop, beside a taller column", cornerRadius: rounded),
                Box(new BoxStyle { Width = 200, Height = 640, Background = theme.Surface, Padding = EdgeInsets.All(Space.S4) },
                    Text("A neighbour taller than the picture", TypeRole.BodyM, theme.TextSecondary)),
            ]),
        ]);
    }
}
