using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The segmented control as three languages draw it, each a set of values of one slot (#814): the SDK's thumb over a
/// track, Material 3's joined segments, and five filters that wrap rather than be cut, as a phone 390 wide needs them.
/// </summary>
[Page("/segmented", Title = "Segmented controls — eQuantic Console")]
public sealed class SegmentedScreen : StatefulComponent
{
    /// <summary>The screen's one level-1 heading.</summary>
    public const string Title = "Segmented controls";

    private static readonly string[] Ranges = ["Day", "Week", "Month"];

    private static readonly string[] Filters =
        ["Todos · 7", "Por verificar · 7", "Em verificação · 0", "Verificado · 0", "Não elegível · 0"];

    private int _range;
    private int _joined = 1;
    private int _filter;

    public override VisualNode Build(ComponentContext context)
    {
        return Column(gap: Space.S4, children:
        [
            Text(Title, TypeRole.Heading, headingLevel: 1),
            // The theme's own: a thumb raised over a track.
            SegmentedControl(Ranges, _range, index => SetState(() => _range = index)),
            // Joined segments: an outline each, one dp of it shared, the outer corners round and a check on the chosen.
            SegmentedControl(Ranges, _joined, index => SetState(() => _joined = index), Joined),
            // Five filters in a phone's width, each label whole.
            Box(new BoxStyle { Width = 390 },
                SegmentedControl(Filters, _filter, index => SetState(() => _filter = index), Wrapping)),
            Stepper(_range, value => SetState(() => _range = value), min: 0, max: 2, label: "range"),
        ]);
    }

    // The small size fits three of the filters on a line of 390.
    private static SegmentedTheme Wrapping => new()
    {
        Overflow = SegmentedOverflow.Wrap,
        Controls = new ControlsTheme { DefaultSize = SizeVariant.Small },
    };

    private static SegmentedTheme Joined => new()
    {
        Track = new PartStyle { Background = ThemeColor.None, Padding = EdgeInsets.Zero },
        Segment = new PartStyle
        {
            Padding = EdgeInsets.Symmetric(12, 0),
            CornerRadius = CornerRadii.Zero,
            Border = new ThemeBorder(1, ColorRole.BorderStrong) { Overlay = true },
        },
        Selected = new PartStyle
        {
            Background = ThemeColor.Of(ColorRole.Subtle, Variant.Secondary),
            Foreground = ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary),
            Elevation = 0,
        },
        First = new PartStyle { CornerRadius = new CornerRadii(999, 0, 0, 999) },
        Last = new PartStyle { CornerRadius = new CornerRadii(0, 999, 999, 0) },
        Only = new PartStyle { CornerRadius = new CornerRadii(999) },
        Gap = -1,
        SelectedGlyph = Icons.Check,
        SelectedMark = new PartStyle { IconSize = 18, Padding = new EdgeInsets(0, 0, 8, 0) },
    };
}
