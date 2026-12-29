using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// Pictures that take the width their layout gives them (#682). Each comes from <c>Images</c>, the catalog the build wrote
/// from <c>wwwroot</c>, so no size is stated here, and each holds its box before its file arrives. The frames are
/// <c>PictureFrames</c>, which the Studio draws too; the logos are SVG, which only the web draws.
/// </summary>
[Page("/pictures", Title = "Pictures — eQuantic Console")]
public sealed class PicturesScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        return Column(gap: Space.S5, width: SizeValue.Fill, children: [
            Text("Pictures sized by their layout", TypeRole.Heading, theme.TextPrimary),
            Text("Each takes the width it is given and the height its aspect asks, before a byte of it arrives.",
                TypeRole.BodyM, theme.TextSecondary),
            // A logo at a height, its width the file's own, and one that follows the colour mode.
            Column(gap: Space.S3, children: [
                Image(Images.BrandLogo, height: 28, fit: ImageFit.Contain, label: "Sample brand"),
                Image(Images.BrandLogo, height: 40, fit: ImageFit.Contain, label: "Sample brand, in the mode's own ink",
                    darkSource: Images.BrandLogoDark),
            ]),
            PictureFrames(Images.Portrait, Images.Workshop),
        ]);
    }
}
