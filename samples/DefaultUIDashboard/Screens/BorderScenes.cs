using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A box's borders as design languages state them (#712), written from their values, and the definition's own cases,
/// each at its own size.
/// <para>
/// One file, compiled into both samples, as <see cref="ShadowScenes"/> is: the dashboard serves it at <c>/borders</c>
/// and PhotonDesktop links it, so the native tests draw each scene through Photon's Reference backend into the golden
/// both targets are compared with (<c>scripts/check-cross-target-goldens.cs</c>).
/// </para>
/// </summary>
public static class BorderScenes
{
    private static readonly ColorToken White = new(Color.White);
    private static readonly ColorToken Black = new(Color.Black);

    /// <summary>A side of 6 alone on a box with a radius of 20, 140 × 100 dp on white: CSS tapers it around the corner.</summary>
    public static VisualNode SideAlone() => Scene(140, 100, White,
        Place(20, 20, Box(new BoxStyle
        {
            Width = 100,
            Height = 60,
            CornerRadius = new CornerRadii(20),
            Border = Border.Only(BorderSides.Bottom, 6, Black),
        })));

    /// <summary>A control's focus and press on a box with no room, neither padding nor border: the focus draws a ring of 2
    /// inside the edge and the press raises the box, 100 × 70 dp on white. Both show at once.</summary>
    public static VisualNode FocusUnderPress() => Scene(100, 70, White,
        Place(20, 20, new Pressable(Box(new BoxStyle
        {
            Width = 60,
            Height = 30,
            Focus = new StyleDiff { Border = new Border(2, Black) },
            Pressed = new StyleDiff { Elevation = 2 },
        }))
        { Label = "Focus under a press", OnPressed = () => { } }));

    /// <summary>A box inside a box, each with a hover that draws a border over no room: the outer one's hover is its own,
    /// 140 × 80 dp on white.</summary>
    public static VisualNode Nested() => Scene(140, 80, White,
        Place(20, 10, Box(new BoxStyle
        {
            Width = 100,
            Height = 60,
            Hover = new StyleDiff { Border = new Border(2, Black) },
        },
        Box(new BoxStyle { Width = 40, Height = 40, Hover = new StyleDiff { Border = new Border(2, Black) } }))));

    /// <summary>A box with an inner shadow of its own whose hover draws a bottom side over no room, gliding.</summary>
    public static VisualNode Glide() => Box(new BoxStyle
    {
        Width = 60,
        Height = 30,
        Background = White,
        Shadows = [new ShadowSpec(0, 0, 6, 0, new ColorToken(Color.FromRgb(0xFF, 0, 0))) { Inner = true }],
        Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 6, Black) },
        Transition = new TransitionSpec(StyleChannels.Shadow, 200),
    });

    private static ColorToken Rgb(uint value) =>
        new(Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value));

    /// <summary>Fluent 2's input in its light theme, at rest, hovered and pressed: 1px on three sides and a darker bottom,
    /// on a radius of 4 (<c>useInputStyles.styles.ts</c> and the light theme's stroke tokens). Three fields of 200 × 32 dp
    /// on 240 × 136 dp of white.</summary>
    public static VisualNode FluentInput() => Scene(240, 136, White,
        Place(20, 8, FluentField(Rgb(0xD1D1D1), Rgb(0x616161))),
        Place(20, 52, FluentField(Rgb(0xC7C7C7), Rgb(0x575757))),
        Place(20, 96, FluentField(Rgb(0xB3B3B3), Rgb(0x4D4D4D))));

    private static VisualNode FluentField(ColorToken stroke, ColorToken accessible) => Box(new BoxStyle
    {
        Width = 200,
        Height = 32,
        CornerRadius = new CornerRadii(4),
        Background = White,
        Border = new Border(new(1, stroke), new(1, stroke), new(1, stroke), new(1, accessible)),
    });

    /// <summary>Material 3's outlined field at rest and focused: 1dp of the outline role and 3dp of primary, on a corner
    /// of 4, drawn over the field and taking no room (<c>OutlinedTextFieldTokens</c>, <c>Border.kt</c>). Two fields of
    /// 200 × 56 dp on 240 × 144 dp of white.</summary>
    public static VisualNode MaterialOutlinedField() => Scene(240, 144, White,
        Place(20, 8, MaterialField(1, Rgb(0x79747E))),
        Place(20, 80, MaterialField(3, Rgb(0x6750A4))));

    private static VisualNode MaterialField(float width, ColorToken color) => Box(new BoxStyle
    {
        Width = 200,
        Height = 56,
        CornerRadius = new CornerRadii(4),
        Border = new Border(width, color) { Overlay = true },
    });

    /// <summary>Carbon's file drop area, 1px of its strong border dashed around 96px, beside a dashed and a dotted box on a
    /// radius of 12, 320 × 128 dp on white (<c>_file-uploader.scss</c>).</summary>
    public static VisualNode DashedAndDotted() => Scene(320, 128, White,
        Place(16, 16, Box(new BoxStyle { Width = 128, Height = 96, Border = new Border(1, Rgb(0x8D8D8D), BorderLine.Dashed) })),
        Place(160, 16, Box(new BoxStyle
        {
            Width = 64, Height = 96, CornerRadius = new CornerRadii(12),
            Border = new Border(2, Black, BorderLine.Dashed),
        })),
        Place(240, 16, Box(new BoxStyle
        {
            Width = 64, Height = 96, CornerRadius = new CornerRadii(12),
            Border = new Border(2, Black, BorderLine.Dotted),
        })));

    /// <summary>A side drawn alone: an accent bar down the start of a card, and a rule under the header of a rounded card,
    /// 320 × 128 dp on white.</summary>
    public static VisualNode Accents() => Scene(320, 128, White,
        Place(16, 16, Box(new BoxStyle
        {
            Width = 128, Height = 96, CornerRadius = new CornerRadii(12), Background = Rgb(0xF3F3F3),
            Border = Border.Only(BorderSides.Start, 4, Rgb(0x0F6CBD)),
        })),
        Place(176, 16, Box(new BoxStyle { Width = 128, Height = 96, CornerRadius = new CornerRadii(12), Background = Rgb(0xF3F3F3), Clip = true },
            Box(new BoxStyle { Width = SizeValue.Fill, Height = 32, Border = Border.Only(BorderSides.Bottom, 1, Rgb(0x616161)) }))));

    /// <summary>
    /// An outlined field's notch (#3011) on a gradient, 240 × 96 dp: a box of 200 × 56 with a radius of 4 and a border of 1
    /// drawn over it, and a label of 60 × 16 across its top edge from <paramref name="start"/>, with 4 on each side of it.
    /// The gap shows the gradient.
    /// </summary>
    public static VisualNode Cutout(float start = 16) =>
        Scene(240, 96, Gradient(), Place(20, 20, Notched(new Border(1, Black) { Overlay = true, Cutout = true }, -8, start)));

    /// <summary>The notch in the bottom side, and in a border of 4 centred on its box's edge (#3011), two boxes on the
    /// gradient, 240 × 176 dp.</summary>
    public static VisualNode CutoutBottomAndCentred() => Scene(240, 176, Gradient(),
        Place(20, 20, Notched(new Border(1, Black) { Overlay = true, Cutout = true }, 48)),
        Place(20, 100, Notched(new Border(4, Black) { Align = BorderAlign.Center, Cutout = true }, -8)));

    /// <summary>The notch in a border of four sides of their own, and in one with no top side, around a child across both
    /// edges of its box, on the gradient, 240 × 176 dp (#3011).</summary>
    public static VisualNode CutoutSides() => Scene(240, 176, Gradient(),
        Place(20, 20, Notched(new Border(new(4, Rgb(0x0F6CBD)), new(2, Black), new(6, Rgb(0x6750A4)), new(3, Black))
        {
            Cutout = true,
        }, -8)),
        Place(20, 100, Notched(Border.Only(BorderSides.Start | BorderSides.End | BorderSides.Bottom, 2, Black) with
        {
            Cutout = true,
        }, -8, height: 72)));

    /// <summary>Two cut-out boxes, each with a raised child that reaches past its bottom edge and over a raised box that
    /// follows it, 240 × 80 dp on white (#3011): the first draws its border over itself, the second inside its edge.</summary>
    public static VisualNode CutoutUnderARaisedChild() => Scene(240, 80, White,
        Place(10, 10, Raised(new Border(1, Black) { Overlay = true, Cutout = true })),
        Place(130, 10, Raised(new Border(1, Black) { Cutout = true })));

    private static VisualNode Raised(Border border) => Column(cross: CrossAlign.Start, children:
    [
        Box(new BoxStyle { Width = 100, Height = 30, Border = border }, Column(cross: CrossAlign.Start, children:
        [
            BorderCutout(Box(new BoxStyle { Width = 40, Height = 16 })),
            Box(new BoxStyle { Width = 40, Height = 30, Background = Rgb(0x008000), Elevation = 2 }),
        ])),
        Box(new BoxStyle { Width = 100, Height = 30, Background = Rgb(0xFF0000), Elevation = 1 }),
    ]);

    /// <summary>A box of 100 × 40 whose border turns red as the header around it collapses, gliding under its other
    /// changes, with a gap or without one (#3011).</summary>
    public static BoxStyle Collapsing(bool cutout)
    {
        var line = new Border(1, Black) { Overlay = true, Cutout = cutout };
        return new BoxStyle
        {
            Width = 100,
            Height = 40,
            Border = line,
            Collapsed = new StyleDiff { Border = line.WithColor(Rgb(0xFF0000)) },
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, 200),
        };
    }

    private static Brush Gradient() => Brush.Linear(GradientDirection.ToRight, Rgb(0xFF8888), Rgb(0x8888FF));

    /// <summary>A box of 200 × 56 on a radius of 4 whose <paramref name="border"/> makes way for a child of 60 by
    /// <paramref name="height"/> at <paramref name="start"/> and <paramref name="top"/>, with 4 on each side of it.</summary>
    private static VisualNode Notched(Border border, float top, float start = 16, float height = 16) =>
        Box(new BoxStyle { Width = 200, Height = 56, CornerRadius = new CornerRadii(4), Border = border },
            Stack(width: SizeValue.Fill, height: SizeValue.Fill, children:
            [
                Place(start, top, BorderCutout(Box(new BoxStyle { Width = 60, Height = height }), padding: 4)),
            ]));

    /// <summary>A scene: its ground, clipped to its size, and each part placed on it.</summary>
    private static VisualNode Scene(float width, float height, Brush ground, params Positioned[] parts) =>
        Box(new BoxStyle { Width = width, Height = height, Background = ground, Clip = true },
            Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [.. parts]));

    /// <summary>A part placed from the scene's top start corner.</summary>
    private static Positioned Place(float start, float top, VisualNode part) => Positioned(part, top: top, start: start);
}
