using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// Every style member reaches an email, or stands in its baseline with the reason why not (#2527). What is compared is
/// the message's markup, which is the whole of what a message is. The stage is the box at rest holding a text: a
/// message has no pointer, no focus, no scroll, no layer behind it and no icon, and refuses the nodes that would say
/// one (<see cref="EmailRefusalParityTests"/>). A part the realizer refuses is drawn as its refusal, so a staged node
/// an email does not carry reads as a node whose members it draws no differently.
/// </summary>
public class StyleCoverageTests : StyleCoverageSuite
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    protected override string Realizer => "an email";

    internal override StageMedium Medium => StageMedium.Message;

    protected override string BaselinePath => PathOf("style-coverage.email.baseline.txt");

    /// <summary>The mean colour a message writes behind a gradient's image, for a client that draws none
    /// (#2528). It moves with the gradient's stops, so left in the comparison it would pass a message with no image at
    /// all: a gradient's members are asked of the image.</summary>
    private static readonly Regex MeanColour = new("(?<=vertical-align: top); background-color: [^;\"]+");

    protected override string? Draw(VisualNode part)
    {
        try
        {
            var message = EmailRealizer.Lower(part, Theme);
            return part is Box { Style.Background: Gradient } ? MeanColour.Replace(message, "", 1) : message;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static string PathOf(string name, [CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, "Coverage", name);
}
