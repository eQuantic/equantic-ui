using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests.AndroidPictures;

/// <summary>
/// Three pictures of the same two colours, 200 by 100 dp each: from a file, and from inside their source as a JPEG and a
/// GIF. The script counts the pixels of each colour on the screen, so it needs no place of any of them.
/// </summary>
public sealed class PicturesPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S4, children:
        [
            Gap(80),
            Image(LoaderCheck.WrittenFile, 200, 100, label: "From a file"),
            Image(Of("jpeg"), 200, 100, label: "A JPEG inside its source"),
            Image(Of("gif"), 200, 100, label: "A GIF inside its source"),
        ]);

    private static string Of(string name) => PictureCases.Everywhere.Single(picture => picture.Name == name).Source;
}
