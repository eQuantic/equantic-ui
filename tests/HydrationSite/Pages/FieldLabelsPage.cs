using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A field in each place its label can sit, empty and holding text (#815), in the looks
/// <c>TheFieldsLabelSitsWhereItIsPlacedTests</c> reads on Photon: a browser says where each label is.
/// </summary>
[Page("/field-labels")]
public sealed class FieldLabelsPage : StatelessComponent
{
    private static InputTheme Placed(LabelPlacement placement) => new()
    {
        LabelPlacement = placement,
        Rest = new FieldParts
        {
            Container = new PartStyle { Padding = EdgeInsets.Symmetric(16, 8) },
            Label = new PartStyle { Role = TypeRole.BodyL, Populated = new PartDiff { Role = TypeRole.Caption } },
        },
    };

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S4, padding: EdgeInsets.All(Space.S4), children:
        [
            TextInput("", _ => { }, title: "Above, empty", helper: "We never share it", style: Placed(LabelPlacement.Above)),
            TextInput("Ada", _ => { }, title: "Above, filled", helper: "We never share it", style: Placed(LabelPlacement.Above)),
            TextInput("", _ => { }, title: "Inside, empty", helper: "We never share it", style: Placed(LabelPlacement.Inside)),
            TextInput("Ada", _ => { }, title: "Inside, filled", helper: "We never share it", style: Placed(LabelPlacement.Inside)),
            TextInput("", _ => { }, title: "Cut out, empty", helper: "We never share it", style: Placed(LabelPlacement.Cutout)),
            TextInput("Ada", _ => { }, title: "Cut out, filled", helper: "We never share it", style: Placed(LabelPlacement.Cutout)),
        ]);
}
